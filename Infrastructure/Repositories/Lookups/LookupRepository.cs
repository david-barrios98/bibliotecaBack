using Application.Abstractions.Lookups;
using Application.Common.Exceptions;
using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Lookups;

public sealed class LookupRepository(AppDbContext dbContext) : ILookupRepository
{
    public async Task<IReadOnlyList<CountryEntity>> GetCountriesAsync(CancellationToken ct)
        => await dbContext.CountryEntities
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(ct);

    public async Task<CountryEntity?> GetCountryByIdAsync(int id, CancellationToken ct)
        => await dbContext.CountryEntities
            .AsNoTracking()
            .Where(x => x.IsActive && x.Id == id)
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<GenderEntity>> GetGendersAsync(CancellationToken ct)
        => await dbContext.GenderEntities
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(ct);

    public async Task<GenderEntity?> GetGenderByIdAsync(int id, CancellationToken ct)
        => await dbContext.GenderEntities
            .AsNoTracking()
            .Where(x => x.IsActive && x.Id == id)
            .SingleOrDefaultAsync(ct);

    public async Task<int> GetOrCreateCountryIdAsync(string codeOrName, CancellationToken ct)
    {
        var raw = (codeOrName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(raw))
            throw new BadRequestAppException("Country no puede ser vacío.");

        var code = raw.ToUpperInvariant();

        var existing = await dbContext.CountryEntities
            .AsNoTracking()
            .Where(x => x.IsActive && x.Code == code)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync(ct);

        if (existing.HasValue) return existing.Value;

        var entity = new CountryEntity
        {
            Code = code,
            Name = code
        };

        await dbContext.CountryEntities.AddAsync(entity, ct);
        await dbContext.SaveChangesAsync(ct);

        return entity.Id;
    }

    public async Task<int> GetOrCreateGenderIdAsync(string name, CancellationToken ct)
    {
        var raw = (name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(raw))
            throw new BadRequestAppException("Gender no puede ser vacío.");

        var existing = await dbContext.GenderEntities
            .AsNoTracking()
            .Where(x => x.IsActive && x.Name == raw)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync(ct);

        if (existing.HasValue) return existing.Value;

        var entity = new GenderEntity
        {
            Name = raw
        };

        await dbContext.GenderEntities.AddAsync(entity, ct);
        await dbContext.SaveChangesAsync(ct);

        return entity.Id;
    }
}

