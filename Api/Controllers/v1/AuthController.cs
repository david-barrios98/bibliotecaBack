using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Auth;
using Application.Features.Auth;
using Infrastructure.Services.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Autenticación para administración (JWT + refresh token).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class AuthController(IMediator mediator) : BaseController
{
    /// <summary>Inicia sesión y retorna access/refresh tokens.</summary>
    /// <response code="200">Tokens emitidos.</response>
    /// <response code="400">Entrada inválida.</response>
    /// <response code="401">Credenciales inválidas.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct)
    {
        try
        {
            return Success(await mediator.Send(new LoginCommand(request), ct));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse<string>.Fail(new List<string> { ex.Message }));
        }
    }

    /// <summary>Renueva tokens usando refresh token (rotación).</summary>
    /// <response code="200">Tokens renovados.</response>
    /// <response code="409">Refresh token inválido o expirado.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequestDto request, CancellationToken ct)
        => Success(await mediator.Send(new RefreshCommand(request), ct));

    /// <summary>Cierra sesión: revoca refresh token y el JWT actual (por jti) hasta su expiración.</summary>
    /// <remarks>Requiere header <c>Authorization: Bearer &lt;token&gt;</c>. Opcionalmente reciba <c>refreshToken</c> en el body.</remarks>
    /// <response code="200">Sesión cerrada.</response>
    [HttpPost("logout")]
    [Authorize]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout([FromBody] RefreshRequestDto? request, CancellationToken ct)
    {
        var auth = HttpContext.Request.Headers.Authorization.ToString();
        var jwt = auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? auth["Bearer ".Length..].Trim()
            : "";

        var jti = string.IsNullOrWhiteSpace(jwt) ? null : TokenService.TryGetJtiFromJwt(jwt);
        var exp = string.IsNullOrWhiteSpace(jwt) ? null : TokenService.TryGetExpUtcFromJwt(jwt);
        var userId = string.IsNullOrWhiteSpace(jwt) ? null : TokenService.TryGetUserIdFromJwt(jwt);

        await mediator.Send(new LogoutCommand(userId, request?.RefreshToken, jti, exp), ct);
        return Success("Sesión cerrada.");
    }
}

