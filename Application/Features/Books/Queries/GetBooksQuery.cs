using Application.Common.Responses;
using Application.DTOs.Books;
using MediatR;

namespace Application.Features.Books.Queries
{
    public record GetBooksQuery(
        PaginationRequest Pagination,
        int? AuthorId,
        string? SearchTerm) : IRequest<PagedResult<BookResponseDto>>;
}
