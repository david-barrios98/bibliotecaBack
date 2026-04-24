using Application.Abstractions.Persons;
using Application.Common.Responses;
using Application.DTOs.Persons;
using MediatR;

namespace Application.Features.Persons.Queries;

public sealed class GetPersonsHandler(IPersonQueries queries) : IRequestHandler<GetPersonsQuery, PagedResult<PersonResponseDto>>
{
    public Task<PagedResult<PersonResponseDto>> Handle(GetPersonsQuery request, CancellationToken ct)
        => queries.GetPersonsAsync(request.Pagination, request.SearchTerm, ct);
}

