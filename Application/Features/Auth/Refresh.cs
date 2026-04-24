using Application.Abstractions.Auth;
using Application.DTOs.Auth;
using MediatR;

namespace Application.Features.Auth;

public record RefreshCommand(RefreshRequestDto Request) : IRequest<TokenResponseDto>;

public sealed class RefreshHandler(ITokenService tokens) : IRequestHandler<RefreshCommand, TokenResponseDto>
{
    public Task<TokenResponseDto> Handle(RefreshCommand request, CancellationToken ct)
        => tokens.RefreshAsync(request.Request.RefreshToken, ct);
}

