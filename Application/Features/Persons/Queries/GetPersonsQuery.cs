using Application.Common.Responses;
using Application.DTOs.Persons;
using MediatR;

namespace Application.Features.Persons.Queries;

public sealed record GetPersonsQuery(PaginationRequest Pagination, string? SearchTerm)
    : IRequest<PagedResult<PersonResponseDto>>;

