using Application.Common.Responses;
using Application.DTOs.Authors;
using MediatR;


namespace Application.Features.Authors.Queries
{
    public record GetAuthorsQuery(PaginationRequest Pagination, string? SearchTerm)
        : IRequest<PagedResult<AuthorResponseDto>>;
}
