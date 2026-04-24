using Application.Abstractions.Lookups;
using Application.DTOs.Lookups;
using MediatR;

namespace Application.Features.Lookups.Countries;

public sealed record GetCountriesQuery : IRequest<IReadOnlyList<CountryResponseDto>>;

public sealed class GetCountriesHandler(ILookupRepository lookups) : IRequestHandler<GetCountriesQuery, IReadOnlyList<CountryResponseDto>>
{
    public async Task<IReadOnlyList<CountryResponseDto>> Handle(GetCountriesQuery request, CancellationToken ct)
    {
        var items = await lookups.GetCountriesAsync(ct);
        return items.Select(x => new CountryResponseDto(x.Id, x.Code, x.Name)).ToList();
    }
}

