using Application.Abstractions;
using Application.Abstractions.Auth;
using Application.DTOs.Auth;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Features.Auth;

public record LoginCommand(LoginRequestDto Request) : IRequest<TokenResponseDto>;

public sealed class LoginHandler(
    IUserRepository users,
    ITokenService tokens) : IRequestHandler<LoginCommand, TokenResponseDto>
{
    public async Task<TokenResponseDto> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await users.GetActiveByUsernameAsync(request.Request.Username, ct);
        if (user is null)
            throw new UnauthorizedAccessException("Usuario o contraseña inválidos.");

        var hasher = new PasswordHasher<UserEntity>();
        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Request.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("Usuario o contraseña inválidos.");

        return await tokens.CreateTokensAsync(user, ct);
    }
}

