using Application.Abstractions.Lookups;
using Application.DTOs.Lookups;
using MediatR;

namespace Application.Features.Lookups.Genders;

public sealed record GetGenderByIdQuery(int Id) : IRequest<GenderResponseDto?>;

public sealed class GetGenderByIdHandler(ILookupRepository lookups) : IRequestHandler<GetGenderByIdQuery, GenderResponseDto?>
{
    public async Task<GenderResponseDto?> Handle(GetGenderByIdQuery request, CancellationToken ct)
    {
        var entity = await lookups.GetGenderByIdAsync(request.Id, ct);
        return entity is null ? null : new GenderResponseDto(entity.Id, entity.Name);
    }
}
