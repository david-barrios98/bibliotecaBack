using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Application.Abstractions.Auth;
using Application.Common.Exceptions;
using Application.Common.Auth;
using Application.DTOs.Auth;
using Domain.Entities;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Services.Auth;

public sealed class TokenService(
    IDistributedCache cache,
    IUserRepository users,
    IOptions<JwtOptions> jwtOptions) : ITokenService
{
    private readonly JwtOptions _opt = jwtOptions.Value;

    private static string RefreshKey(string tokenHash) => $"auth:refresh:{tokenHash}";
    private static string RevokedJtiKey(string jti) => $"auth:revoked-jti:{jti}";
    private static string UserSidKey(int userId) => $"auth:user-sid:{userId}";
    private static string UserRefreshPointerKey(int userId) => $"auth:user-refresh:{userId}";

    public async Task<TokenResponseDto> CreateTokensAsync(UserEntity user, CancellationToken ct)
    {
        var sid = Guid.NewGuid().ToString("N");
        return await CreateTokensInternalAsync(user, sid, rotateFromRefreshHash: null, ct);
    }

    private async Task<TokenResponseDto> CreateTokensInternalAsync(
        UserEntity user,
        string sid,
        string? rotateFromRefreshHash,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var accessExp = now.AddMinutes(_opt.AccessTokenMinutes);
        var refreshExp = now.AddDays(_opt.RefreshTokenDays);

        var jti = Guid.NewGuid().ToString("N");
        var access = CreateJwt(user, jti, sid, accessExp);

        var refresh = GenerateRefreshToken();
        var refreshHash = Sha256(refresh);

        var prevRefreshHash = await cache.GetStringAsync(UserRefreshPointerKey(user.Id), ct);
        if (!string.IsNullOrWhiteSpace(prevRefreshHash) && !string.Equals(prevRefreshHash, rotateFromRefreshHash, StringComparison.Ordinal))
        {
            await cache.RemoveAsync(RefreshKey(prevRefreshHash), ct);
        }

        await cache.SetStringAsync(
            UserSidKey(user.Id),
            sid,
            new DistributedCacheEntryOptions { AbsoluteExpiration = refreshExp },
            ct);

        await cache.SetStringAsync(
            UserRefreshPointerKey(user.Id),
            refreshHash,
            new DistributedCacheEntryOptions { AbsoluteExpiration = refreshExp },
            ct);

        await cache.SetStringAsync(
            RefreshKey(refreshHash),
            $"{user.Id}:{user.Username}:{user.Role}:{sid}",
            new DistributedCacheEntryOptions { AbsoluteExpiration = refreshExp },
            ct);

        return new TokenResponseDto(access, accessExp, refresh, refreshExp);
    }

    public async Task<TokenResponseDto> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var refreshHash = Sha256(refreshToken);
        var key = RefreshKey(refreshHash);
        var value = await cache.GetStringAsync(key, ct);
        if (string.IsNullOrWhiteSpace(value))
            throw new UnauthorizedAppException("Refresh token inválido o expirado.");

        var parts = value.Split(':');
        var userId = int.Parse(parts[0]);
        var username = parts[1];
        var sid = parts.Length >= 4 ? parts[3] : null;
        if (string.IsNullOrWhiteSpace(sid))
            throw new UnauthorizedAppException("Refresh token inválido o expirado.");

        // Debe ser el ÚLTIMO refresh emitido para este usuario
        var currentRefreshHash = await cache.GetStringAsync(UserRefreshPointerKey(userId), ct);
        if (!string.Equals(currentRefreshHash, refreshHash, StringComparison.Ordinal))
            throw new UnauthorizedAppException("Refresh token inválido o expirado.");

        // La sesión debe seguir activa (single-session)
        var currentSid = await cache.GetStringAsync(UserSidKey(userId), ct);
        if (!string.Equals(currentSid, sid, StringComparison.Ordinal))
            throw new UnauthorizedAppException("Sesión expirada. Inicie sesión nuevamente.");

        // Rotación: invalidar el refresh anterior
        await cache.RemoveAsync(key, ct);

        var user = await users.GetActiveByUsernameAsync(username, ct);
        if (user is null || user.Id != userId)
            throw new UnauthorizedAppException("Usuario inválido.");

        // Refresh NO crea una nueva sesión; mantiene el mismo sid pero rota refresh/access.
        return await CreateTokensInternalAsync(user, sid, rotateFromRefreshHash: refreshHash, ct);
    }

    public async Task RevokeAsync(int? userId, string? refreshToken, string? accessTokenJti, DateTime? accessTokenExpiresAtUtc, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = Sha256(refreshToken);
            await cache.RemoveAsync(RefreshKey(hash), ct);
        }

        if (userId.HasValue)
        {
            // Invalidar sesión completa (single-session): access tokens previos dejan de ser válidos por mismatch de sid
            var pointer = await cache.GetStringAsync(UserRefreshPointerKey(userId.Value), ct);
            if (!string.IsNullOrWhiteSpace(pointer))
                await cache.RemoveAsync(RefreshKey(pointer), ct);

            await cache.RemoveAsync(UserRefreshPointerKey(userId.Value), ct);
            await cache.RemoveAsync(UserSidKey(userId.Value), ct);
        }

        if (!string.IsNullOrWhiteSpace(accessTokenJti) && accessTokenExpiresAtUtc.HasValue)
        {
            await cache.SetStringAsync(
                RevokedJtiKey(accessTokenJti),
                "1",
                new DistributedCacheEntryOptions { AbsoluteExpiration = accessTokenExpiresAtUtc.Value },
                ct);
        }
    }

    public static string? TryGetJtiFromJwt(string jwt)
    {
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(jwt);
        return token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;
    }

    public static int? TryGetUserIdFromJwt(string jwt)
    {
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(jwt);
        var sub = token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
        return int.TryParse(sub, out var id) ? id : null;
    }

    public static string? TryGetSidFromJwt(string jwt)
    {
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(jwt);
        return token.Claims.FirstOrDefault(c => c.Type == "sid")?.Value;
    }

    public static DateTime? TryGetExpUtcFromJwt(string jwt)
    {
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(jwt);
        var exp = token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Exp)?.Value;
        if (exp is null) return null;
        if (!long.TryParse(exp, out var seconds)) return null;
        return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
    }

    public static async Task<bool> IsJtiRevokedAsync(IDistributedCache cache, string jti, CancellationToken ct)
        => (await cache.GetStringAsync(RevokedJtiKey(jti), ct)) == "1";

    public static async Task<bool> IsSidCurrentAsync(IDistributedCache cache, int userId, string sid, CancellationToken ct)
        => (await cache.GetStringAsync(UserSidKey(userId), ct)) == sid;

    private string CreateJwt(UserEntity user, string jti, string sid, DateTime expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(_opt.SigningKey))
            throw new InvalidOperationException("Jwt:SigningKey no está configurado.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.Username),
            new(JwtRegisteredClaimNames.Jti, jti),
            new("sid", sid),
            new(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    private static string Sha256(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

