using Api.Helpers;
using Application.Common.Responses;
using Application.DTOs.Books;
using Application.Features.Books.Commands;
using Application.Features.Books.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.v1;

/// <summary>
/// Libros: consultas, alta/edición con portada opcional (multipart) y borrado.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class BookController(IMediator mediator) : BaseController
{
    /// <summary>Lista libros con paginación y filtros opcionales.</summary>
    /// <remarks>
    /// Ejemplo: <c>GET /api/v1.0/Book/List?pageNumber=1&amp;pageSize=10&amp;authorId=2&amp;searchTerm=api</c>
    /// </remarks>
    /// <response code="200">Listado paginado.</response>
    /// <response code="404">Sin ítems en la página solicitada (según reglas de negocio del listado).</response>
    [HttpGet("List")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BookResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBooks(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] int? authorId,
        [FromQuery] string? searchTerm,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetBooksQuery(pagination, authorId, searchTerm), ct);
        return SuccessOrNotFound(result);
    }

    /// <summary>Obtiene un libro por id (detalle para edición: páginas, fechas, género, ejemplares).</summary>
    /// <remarks>Incluye <c>copies</c>: ejemplares activos del libro. La portada devuelve URL absoluta si existe.</remarks>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<BookDetailResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBookById(int id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetBookByIdQuery(id), ct);
        return SuccessOrNotFound(result);
    }

    /// <summary>Agrega un ejemplar al libro (correlativo siguiente; <c>copyCode</c> obligatorio y único por libro).</summary>
    /// <param name="id">Id del libro.</param>
    /// <param name="request">Body con <c>copyCode</c> (ej. BC-0001).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <remarks>Ejemplo: <c>{{ "copyCode": "BC-0002" }}</c>.</remarks>
    /// <response code="201">Ejemplar creado.</response>
    /// <response code="400">Validación.</response>
    /// <response code="404">Libro no existe.</response>
    /// <response code="409">Código de ejemplar duplicado para ese libro.</response>
    [HttpPost("{id:int}/Copies")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<BookCopyResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddBookCopy(int id, [FromBody] AddBookCopyRequestDto request, CancellationToken ct)
    {
        var dto = await mediator.Send(new AddBookCopyCommand(id, request), ct);
        return CreatedAtAction(nameof(GetBookById), new { id, version = "1.0" }, ApiResponse<BookCopyResponseDto>.Ok(dto));
    }

    /// <summary>Actualiza el código visible de un ejemplar.</summary>
    /// <param name="id">Id del libro.</param>
    /// <param name="copyId">Id del ejemplar (<c>BookCopies.Id</c>).</param>
    /// <param name="request">Nuevo <c>copyCode</c> (no vacío; único por libro).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <response code="200">Ejemplar actualizado.</response>
    /// <response code="400">Validación.</response>
    /// <response code="404">Libro o ejemplar no encontrado.</response>
    /// <response code="409">Otro ejemplar ya usa ese código.</response>
    [HttpPut("{id:int}/Copies/{copyId:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<BookCopyResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateBookCopy(int id, int copyId, [FromBody] UpdateBookCopyRequestDto request, CancellationToken ct)
    {
        var dto = await mediator.Send(new UpdateBookCopyCommand(id, copyId, request), ct);
        return Success(dto);
    }

    /// <summary>Elimina (baja lógica) un ejemplar.</summary>
    /// <param name="id">Id del libro.</param>
    /// <param name="copyId">Id del ejemplar.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <remarks>No permite borrar el único ejemplar activo ni uno con préstamo sin devolver.</remarks>
    /// <response code="200">Ejemplar eliminado.</response>
    /// <response code="404">Libro o ejemplar no encontrado.</response>
    /// <response code="409">Préstamo activo o único ejemplar.</response>
    [HttpDelete("{id:int}/Copies/{copyId:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteBookCopy(int id, int copyId, CancellationToken ct)
    {
        await mediator.Send(new DeleteBookCopyCommand(id, copyId), ct);
        return Success("Ejemplar eliminado correctamente");
    }

    /// <summary>
    /// Crea un libro. Cuerpo multipart/form-data (no JSON).
    /// </summary>
    /// <remarks>
    /// <para>Campos del formulario (tipos típicos en Swagger UI):</para>
    /// <list type="bullet">
    /// <item><description><c>Title</c> (string), obligatorio.</description></item>
    /// <item><description><c>NumberOfPages</c> (int &gt; 0).</description></item>
    /// <item><description><c>PublishedDate</c> (datetime).</description></item>
    /// <item><description><c>GenderId</c> (int): id del lookup <c>/Gender/List</c>.</description></item>
    /// <item><description><c>AuthorId</c> (int).</description></item>
    /// <item><description><c>CoverImage</c> (file, opcional) — imagen de portada.</description></item>
    /// </list>
    /// <para>Ejemplo mínimo (curl):</para>
    /// <code>
    /// curl -X POST "https://localhost:7198/api/v1.0/Book" \
    ///   -F "Title=Mi libro" -F "NumberOfPages=120" -F "PublishedDate=2024-01-15" \
    ///   -F "GenderId=1" -F "AuthorId=1" -F "CoverImage=@./portada.png"
    /// </code>
    /// </remarks>
    /// <response code="201">Libro creado; respuesta incluye URL de portada si se subió archivo.</response>
    /// <response code="400">Validación (FluentValidation o modelo).</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<BookResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateBook([FromForm] CreateBookRequestDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateBookCommand(request), ct);
        return CreatedAtAction(nameof(GetBookById), new { id = result.Id, version = "1.0" }, ApiResponse<BookResponseDto>.Ok(result));
    }

    /// <summary>
    /// Actualiza un libro. Mismo contrato multipart/form-data que la creación.
    /// Si <c>CoverImage</c> es null, se conserva la imagen anterior.
    /// </summary>
    /// <response code="200">Actualizado.</response>
    /// <response code="400">Validación.</response>
    /// <response code="404">Libro no existe.</response>
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateBook(int id, [FromForm] UpdateBookRequestDto request, CancellationToken ct)
    {
        await mediator.Send(new UpdateBookCommand(id, request), ct);
        return Success("Libro actualizado correctamente");
    }

    /// <summary>Elimina un libro y su archivo de portada si existía.</summary>
    /// <response code="200">Eliminado.</response>
    /// <response code="404">Libro no encontrado.</response>
    [HttpDelete("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteBook(int id, CancellationToken ct)
    {
        await mediator.Send(new DeleteBookCommand(id), ct);
        return Success("Libro eliminado correctamente");
    }
}
