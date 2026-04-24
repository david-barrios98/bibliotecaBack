using Microsoft.AspNetCore.Http;

namespace Application.DTOs.Books;

public record BookResponseDto(
    int Id,
    string Title,
    string Gender,
    string CoverUrl, // URL absoluta para el Front
    int AuthorId,
    string AuthorName,
    int? CopyNumber = null,
    string? CopyCode = null);

/// <summary>
/// Detalle de libro para GET por id (incluye datos de formulario + ejemplares).
/// </summary>
public sealed record BookDetailResponseDto(
    int Id,
    string Title,
    string Gender,
    int GenderId,
    int NumberOfPages,
    DateTime PublishedDate,
    string CoverUrl,
    int AuthorId,
    string AuthorName,
    IReadOnlyList<BookCopyResponseDto> Copies);

public sealed record BookCopyResponseDto(int Id, int BookId, int CopyNumber, string CopyCode);

public sealed class AddBookCopyRequestDto
{
    /// <summary>Código visible del ejemplar (ej. BC-0001). Único por libro entre ejemplares activos.</summary>
    public string CopyCode { get; set; } = null!;
}

public sealed class UpdateBookCopyRequestDto
{
    /// <summary>Nuevo código visible; único por libro entre ejemplares activos.</summary>
    public string CopyCode { get; set; } = null!;
}

public class CreateBookRequestDto
{
    public string Title { get; set; } = null!;
    public int NumberOfPages { get; set; }
    public DateTime PublishedDate { get; set; }

    /// <summary>Id del género (lookup). Consumir <c>GET /Gender/List</c> en el front.</summary>
    public int GenderId { get; set; }

    public int AuthorId { get; set; }
    public IFormFile? CoverImage { get; set; } // Archivo físico
}

public class UpdateBookRequestDto
{
    public string Title { get; set; } = null!;
    public int NumberOfPages { get; set; }
    public DateTime PublishedDate { get; set; }

    /// <summary>Id del género (lookup).</summary>
    public int GenderId { get; set; }

    public int AuthorId { get; set; }
    public IFormFile? CoverImage { get; set; } // Si es null, mantenemos la imagen anterior
}



