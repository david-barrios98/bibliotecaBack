using Api.Helpers;
using Application.Abstractions.Reports;
using Application.DTOs.Reports;
using Application.Common.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Reportes de lectura (consultas SQL / Dapper agregadas).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class ReportController(IReportQueries reportQueries) : BaseController
{
    /// <summary>
    /// Resumen por autor: cantidad de libros, páginas totales y promedio de páginas.
    /// </summary>
    /// <response code="200">Lista de filas de informe.</response>
    /// <response code="404">Lista vacía (sin datos que mostrar).</response>
    [HttpGet("Authors-Books-Summary")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<List<AuthorBookReportDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuthorsBooksSummary(CancellationToken ct)
    {
        var result = await reportQueries.GetAuthorsBookSummaryAsync(ct);
        return SuccessOrNotFound(result);
    }

    /// <summary>
    /// Panel de métricas: top autores por páginas, autores sin libros, promedio global y conteos.
    /// </summary>
    /// <response code="200">DTO agregado <see cref="SummaryReportDto"/>.</response>
    /// <response code="404">Sin datos para armar el resumen (vacío).</response>
    [HttpGet("Total-Summary")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<SummaryReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
    {
        var result = await reportQueries.GetSummaryAsync(ct);

        return SuccessOrNotFound(result);
    }
}
