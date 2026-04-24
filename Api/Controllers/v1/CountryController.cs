using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Lookups;
using Application.Features.Lookups.Countries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Lookups de países (para combos en frontend).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class CountryController(IMediator mediator) : BaseController
{
    /// <summary>Lista países activos.</summary>
    /// <remarks>Ejemplo: <c>GET /api/v1.0/Country/List</c></remarks>
    /// <response code="200">Lista completa (puede ser vacía si no hay datos).</response>
    [HttpGet("List")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CountryResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
        => Success(await mediator.Send(new GetCountriesQuery(), ct));

    /// <summary>Obtiene un país por Id.</summary>
    /// <param name="id">Id del país.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="200">País encontrado.</response>
    /// <response code="404">País no existe o está inactivo.</response>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<CountryResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => SuccessOrNotFound(await mediator.Send(new GetCountryByIdQuery(id), ct));
}

