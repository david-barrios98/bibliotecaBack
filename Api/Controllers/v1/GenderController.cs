using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Lookups;
using Application.Features.Lookups.Genders;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Lookups de género de libro (para combos en frontend).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class GenderController(IMediator mediator) : BaseController
{
    /// <summary>Lista géneros activos.</summary>
    /// <remarks>Ejemplo: <c>GET /api/v1.0/Gender/List</c></remarks>
    /// <response code="200">Lista completa (puede ser vacía si no hay datos).</response>
    [HttpGet("List")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<GenderResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
        => Success(await mediator.Send(new GetGendersQuery(), ct));

    /// <summary>Obtiene un género por Id.</summary>
    /// <param name="id">Id del género.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="200">Género encontrado.</response>
    /// <response code="404">Género no existe o está inactivo.</response>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<GenderResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => SuccessOrNotFound(await mediator.Send(new GetGenderByIdQuery(id), ct));
}
