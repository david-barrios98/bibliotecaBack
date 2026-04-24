using Application.Common.Responses;
using Application.DTOs.Books;
using Domain.Entities;

namespace Application.Abstractions.Books;

public interface IBookQueries
{
    Task<BookEntity?> GetBookByIdAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<BookCopyResponseDto>> GetBookCopiesForBookAsync(int bookId, CancellationToken ct);

    Task<PagedResult<BookResponseDto>> GetBooksAsync(
        PaginationRequest request,
        int? authorId,
        string? searchTerm,
        CancellationToken ct);
}
