using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Persons;
using Application.Features.Persons.Commands;
using Application.Features.Persons.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Personas (prestatarios): alta y consultas para préstamos/reportes.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class PersonController(IMediator mediator) : BaseController
{
    /// <summary>Listado paginado de personas con búsqueda opcional.</summary>
    /// <remarks>Ejemplo: <c>GET /api/v1.0/Person/List?pageNumber=1&amp;pageSize=10&amp;searchTerm=maria</c></remarks>
    [HttpGet("List")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PersonResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] string? searchTerm,
        CancellationToken ct)
        => SuccessOrNotFound(await mediator.Send(new GetPersonsQuery(pagination, searchTerm), ct));

    /// <summary>Crea una persona (prestatario).</summary>
    /// <remarks>Ejemplo: <c>POST /api/v1.0/Person</c> con body JSON <c>firstName</c>, <c>lastName</c>, opcionales <c>address</c>, <c>email</c>, <c>phone</c>.</remarks>
    /// <response code="201">Persona creada; cabecera Location apunta al GET por id.</response>
    /// <response code="400">Validación.</response>
    /// <response code="409">Correo electrónico ya registrado.</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PersonResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreatePersonRequestDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreatePersonCommand(request), ct);
        var response = ApiResponse<PersonResponseDto>.Ok(result);
        return CreatedAtAction(nameof(GetById), new { id = result.Id, version = "1.0" }, response);
    }

    /// <summary>Actualiza los datos de una persona.</summary>
    /// <response code="200">Persona actualizada.</response>
    /// <response code="400">Validación.</response>
    /// <response code="404">No existe o está dada de baja.</response>
    /// <response code="409">Correo duplicado.</response>
    [HttpPut("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PersonResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePersonRequestDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdatePersonCommand(id, request), ct);
        return Success(result);
    }

    /// <summary>Baja lógica de la persona.</summary>
    /// <remarks>No permite borrar si tiene préstamos sin devolver (activos).</remarks>
    /// <response code="200">Baja aplicada.</response>
    /// <response code="404">No existe o ya estaba inactiva.</response>
    /// <response code="409">Tiene préstamos activos.</response>
    [HttpDelete("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await mediator.Send(new DeletePersonCommand(id), ct);
        return Success("Persona eliminada correctamente.");
    }

    /// <summary>Obtiene una persona por Id.</summary>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PersonResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => SuccessOrNotFound(await mediator.Send(new GetPersonByIdQuery(id), ct));
}

