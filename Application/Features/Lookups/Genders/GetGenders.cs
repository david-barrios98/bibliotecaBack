using Application.Abstractions.Lookups;
using Application.DTOs.Lookups;
using MediatR;

namespace Application.Features.Lookups.Genders;

public sealed record GetGendersQuery : IRequest<IReadOnlyList<GenderResponseDto>>;

public sealed class GetGendersHandler(ILookupRepository lookups) : IRequestHandler<GetGendersQuery, IReadOnlyList<GenderResponseDto>>
{
    public async Task<IReadOnlyList<GenderResponseDto>> Handle(GetGendersQuery request, CancellationToken ct)
    {
        var items = await lookups.GetGendersAsync(ct);
        return items.Select(x => new GenderResponseDto(x.Id, x.Name)).ToList();
    }
}
