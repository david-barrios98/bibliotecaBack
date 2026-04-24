using Application.Abstractions.Authors;
using Application.Common.Responses;
using Application.DTOs.Authors;
using MediatR;


namespace Application.Features.Authors.Queries
{
    public class GetAuthorsHandler : IRequestHandler<GetAuthorsQuery, PagedResult<AuthorResponseDto>>
    {
        private readonly IAuthorQueries _authorQueries;

        public GetAuthorsHandler(IAuthorQueries authorQueries)
        {
            _authorQueries = authorQueries;
        }

        public async Task<PagedResult<AuthorResponseDto>> Handle(GetAuthorsQuery request, CancellationToken ct)
        {
            return await _authorQueries.GetAuthorsAsync(request.Pagination, request.SearchTerm, ct);
        }
    }
}
