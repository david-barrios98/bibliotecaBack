using Application.Abstractions.Persons;
using Application.DTOs.Persons;
using MediatR;

namespace Application.Features.Persons.Queries;

public sealed record GetPersonByIdQuery(int Id) : IRequest<PersonResponseDto?>;

public sealed class GetPersonByIdHandler(IPersonQueries queries) : IRequestHandler<GetPersonByIdQuery, PersonResponseDto?>
{
    public Task<PersonResponseDto?> Handle(GetPersonByIdQuery request, CancellationToken ct)
        => queries.GetPersonByIdAsync(request.Id, ct);
}

