using Domain.Entities;

namespace Application.Abstractions.Books;

public interface IBookRepository
{
    Task<BookEntity?> GetByIdAsync(int id, CancellationToken ct);
    Task AddBookAsync(BookEntity book, CancellationToken ct);
    Task UpdateBookAsync(BookEntity book, CancellationToken ct);
    Task DeleteAsync(BookEntity book, CancellationToken ct);
    Task<bool> ExistsAsync(int id, CancellationToken ct);

    /// <summary>Registra un nuevo ejemplar (correlativo siguiente; código opcional único por libro).</summary>
    Task<BookCopyEntity> AddBookCopyAsync(int bookId, string copyCode, CancellationToken ct);

    /// <summary>Actualiza el código opcional del ejemplar (debe pertenecer al libro).</summary>
    Task<BookCopyEntity> UpdateBookCopyAsync(int bookId, int copyId, string copyCode, CancellationToken ct);

    /// <summary>Baja lógica del ejemplar si no tiene préstamo activo y no es el único activo del libro.</summary>
    Task DeleteBookCopyAsync(int bookId, int copyId, CancellationToken ct);
}

