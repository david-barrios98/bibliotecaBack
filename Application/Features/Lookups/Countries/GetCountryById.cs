using Application.Abstractions.Lookups;
using Application.DTOs.Lookups;
using MediatR;

namespace Application.Features.Lookups.Countries;

public sealed record GetCountryByIdQuery(int Id) : IRequest<CountryResponseDto?>;

public sealed class GetCountryByIdHandler(ILookupRepository lookups) : IRequestHandler<GetCountryByIdQuery, CountryResponseDto?>
{
    public async Task<CountryResponseDto?> Handle(GetCountryByIdQuery request, CancellationToken ct)
    {
        var entity = await lookups.GetCountryByIdAsync(request.Id, ct);
        return entity is null ? null : new CountryResponseDto(entity.Id, entity.Code, entity.Name);
    }
}

