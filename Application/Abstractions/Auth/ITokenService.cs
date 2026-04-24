using Application.DTOs.Auth;
using Domain.Entities;

namespace Application.Abstractions.Auth;

public interface ITokenService
{
    Task<TokenResponseDto> CreateTokensAsync(UserEntity user, CancellationToken ct);
    Task<TokenResponseDto> RefreshAsync(string refreshToken, CancellationToken ct);
    Task RevokeAsync(int? userId, string? refreshToken, string? accessTokenJti, DateTime? accessTokenExpiresAtUtc, CancellationToken ct);
}

