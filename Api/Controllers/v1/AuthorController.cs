using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Authors;
using Application.Features.Authors.Commands;
using Application.Features.Authors.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Gestión de autores (CRUD + listados paginados).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class AuthorController(IMediator mediator) : BaseController
{
    /// <summary>
    /// Lista autores paginados (solo no eliminados lógicamente).
    /// </summary>
    /// <remarks>
    /// Ejemplo: <c>GET /api/v1.0/Author/List?pageNumber=1&amp;pageSize=10</c>
    /// </remarks>
    /// <param name="pagination">Número de página y tamaño (ver <see cref="PaginationRequest.PageSize"/> máximo 50).</param>
    /// <param name="searchTerm">Texto opcional para buscar por nombre/apellido/email/país.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="200">
    /// Éxito: envoltorio <see cref="ApiResponse{T}"/> con datos <see cref="PagedResult{T}"/> de <see cref="AuthorResponseDto"/>.
    /// Lista vacía de ítems ⇒ 404 (método SuccessOrNotFound del controlador base).
    /// </response>
    /// <response code="404">
    /// Sin registros coincidentes o recurso ausente (<see cref="PagedResult{T}.Items"/> vacío en listados sin ítems).
    /// </response>
    /// <response code="500">Error no controlado.</response>
    [HttpGet("List")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuthorResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuthors(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] string? searchTerm,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetAuthorsQuery(pagination, searchTerm), ct);
        return SuccessOrNotFound(result);
    }

    /// <summary>Obtiene un autor por identificador.</summary>
    /// <param name="id">Id del autor.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="200">Autor encontrado.</response>
    /// <response code="404">Autor no existe o está eliminado.</response>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AuthorResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuthorById(int id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetAuthorByIdQuery(id), ct);
        return SuccessOrNotFound(result);
    }

    /// <summary>Crea un autor.</summary>
    /// <param name="request">Nombre, apellidos, fecha de nacimiento, país, biografía opcional.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="201">Autor creado; cabecera Location apunta a <c>GET</c> por id.</response>
    /// <response code="400">Validación FluentValidation (modelo inválido).</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AuthorResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAuthor(
        [FromBody] AuthorRequestDto request,
        CancellationToken ct)
    {
        var result = await mediator.Send(new CreateAuthorCommand(request), ct);

        var response = ApiResponse<AuthorResponseDto>.Ok(result);
        return CreatedAtAction(nameof(GetAuthorById), new { id = result.Id, version = "1.0" }, response);
    }

    /// <summary>Actualiza un autor existente.</summary>
    /// <response code="200">Actualización correcta (mensaje en <see cref="ApiResponse{T}.Data"/>).</response>
    /// <response code="400">Validación.</response>
    /// <response code="404">Autor no encontrado (dominio).</response>
    [HttpPut("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAuthor(
        int id,
        [FromBody] AuthorRequestDto request,
        CancellationToken ct)
    {
        await mediator.Send(new UpdateAuthorCommand(id, request), ct);
        return Success("Autor actualizado correctamente");
    }

    /// <summary>Eliminación lógica del autor (si no tiene libros asociados).</summary>
    /// <response code="200">Eliminado correctamente.</response>
    /// <response code="400">Validación.</response>
    /// <response code="409">Autor con libros asociados (no se puede borrar).</response>
    /// <response code="404">Autor no existe.</response>
    [HttpDelete("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAuthor(int id, CancellationToken ct)
    {
        await mediator.Send(new DeleteAuthorCommand(id), ct);
        return Success("Autor eliminado correctamente");
    }
}
