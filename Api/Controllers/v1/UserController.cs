using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Users;
using Application.Features.Users.Commands;
using Application.Features.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Administración de usuarios del sistema (solo admin).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class UserController(IMediator mediator) : BaseController
{
    /// <summary>Lista usuarios paginados.</summary>
    [HttpGet("List")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetUsersQuery(pagination, search), ct);
        return SuccessOrNotFound(result);
    }

    /// <summary>Obtiene un usuario por id.</summary>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetUserByIdQuery(id), ct);
        return SuccessOrNotFound(result);
    }

    /// <summary>Crea un usuario.</summary>
    /// <remarks>El password se almacena como hash seguro, no reversible.</remarks>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequestDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateUserCommand(request), ct);
        var response = ApiResponse<UserResponseDto>.Ok(result);
        return CreatedAtAction(nameof(GetById), new { id = result.Id, version = "1.0" }, response);
    }

    /// <summary>Actualiza username/role/password/estado.</summary>
    [HttpPut("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequestDto request, CancellationToken ct)
    {
        await mediator.Send(new UpdateUserCommand(id, request), ct);
        return Success("Usuario actualizado correctamente");
    }

    /// <summary>Eliminación lógica (desactiva el usuario).</summary>
    [HttpDelete("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await mediator.Send(new DeleteUserCommand(id), ct);
        return Success("Usuario desactivado correctamente");
    }
}

