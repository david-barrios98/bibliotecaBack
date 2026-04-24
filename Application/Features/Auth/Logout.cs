using Application.Abstractions.Auth;
using MediatR;

namespace Application.Features.Auth;

public record LogoutCommand(int? UserId, string? RefreshToken, string? AccessTokenJti, DateTime? AccessTokenExpiresAtUtc) : IRequest;

public sealed class LogoutHandler(ITokenService tokens) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken ct)
        => await tokens.RevokeAsync(request.UserId, request.RefreshToken, request.AccessTokenJti, request.AccessTokenExpiresAtUtc, ct);
}

