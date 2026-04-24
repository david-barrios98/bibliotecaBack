using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Loans;
using Application.Features.Books.Commands;
using Application.Features.Loans.Commands;
using Application.Features.Loans.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Préstamos de libros: alta, listado filtrado y devolución.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class LoanController(IMediator mediator) : BaseController
{
    /// <summary>Registra un préstamo activo para un libro sin préstamo vigente.</summary>
    /// <remarks>
    /// El cuerpo es JSON (<c>application/json</c>). La persona debe existir previamente (<c>POST /Person</c>). Ejemplo:
    /// <code>
    /// {
    ///   "bookId": 1,
    ///   "personId": 3,
    ///   "loanDate": "2026-04-01T10:00:00Z",
    ///   "dueDate": "2026-04-22T10:00:00Z"
    /// }
    /// </code>
    /// </remarks>
    /// <response code="200">Préstamo registrado (respuesta estándar <see cref="ApiResponse{T}"/> con <see cref="LoanResponseDto"/>).</response>
    /// <response code="400">Validación de entrada.</response>
    /// <response code="404">Libro no existe.</response>
    /// <response code="409">Libro ya tiene préstamo activo o fechas inconsistentes.</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<LoanResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateLoan([FromBody] CreateLoanRequestDto request, CancellationToken ct)
    {
        var command = new CreateLoanCommand(
            request.BookId,
            request.PersonId,
            request.LoanDate,
            request.DueDate);

        var result = await mediator.Send(command, ct);
        return FromResult(result);
    }

    /// <summary>Listado paginado de préstamos con filtros opcionales.</summary>
    /// <param name="pagination">Paginación (página y tamaño).</param>
    /// <param name="status">Filtrar por estado (ej. <c>Active</c>, <c>Returned</c>).</param>
    /// <param name="bookId">Filtrar por libro.</param>
    /// <param name="searchTerm">Texto opcional para buscar por título del libro o nombre/apellido de la persona.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="200">Lista en <see cref="PagedResult{T}"/>.</response>
    [HttpGet("List")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LoanResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLoans(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] string? status,
        [FromQuery] int? bookId,
        [FromQuery] string? searchTerm,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetLoansQuery(pagination, status, bookId, searchTerm), ct);
        return Success(result);
    }

    /// <summary>
    /// Devuelve un libro prestado (marca préstamo como devuelto).
    /// </summary>
    /// <remarks>
    /// Ruta explícita (versión 1.0): <c>PUT /api/v1.0/Loan/{id}/return</c>
    /// <para>No lleva cuerpo. El <c>id</c> es el identificador del préstamo (<c>Loan.Id</c>), no del libro.</para>
    /// <para>Ejemplo: <c>curl -X PUT "https://localhost:7198/api/v1.0/Loan/5/return"</c></para>
    /// </remarks>
    /// <param name="id">Id del préstamo (<c>Loan.Id</c>).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="200">Devolución registrada.</response>
    /// <response code="404">Préstamo no existe.</response>
    /// <response code="409">El préstamo ya estaba devuelto.</response>
    [HttpPut("{id:int}/return")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReturnBook(int id, CancellationToken ct)
    {
        var r = await mediator.Send(new ReturnBookCommand(id), ct);
        if (!r.Success) return FromResult(r);
        return Success("Libro devuelto correctamente");
    }
}
