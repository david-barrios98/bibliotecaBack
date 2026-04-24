using Application.Abstractions.Persons;
using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Persons;

public sealed class PersonRepository(AppDbContext context) : IPersonRepository
{
    public async Task AddAsync(PersonEntity person, CancellationToken ct)
    {
        await context.PersonEntities.AddAsync(person, ct);
    }

    public async Task<PersonEntity?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await context.PersonEntities
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive, ct);
    }

    public async Task<bool> IsEmailTakenAsync(string normalizedEmail, CancellationToken ct)
    {
        return await context.PersonEntities
            .AnyAsync(p => p.IsActive && p.Email == normalizedEmail, ct);
    }

    public async Task<bool> IsEmailTakenByAnotherPersonAsync(string normalizedEmail, int excludePersonId,
        CancellationToken ct)
    {
        return await context.PersonEntities
            .AnyAsync(p => p.IsActive && p.Email == normalizedEmail && p.Id != excludePersonId, ct);
    }

    public async Task<bool> HasActiveLoansAsync(int personId, CancellationToken ct)
    {
        return await context.LoanEntities.AnyAsync(
            l => l.PersonId == personId && l.IsActive && l.ReturnDate == null,
            ct);
    }

    public Task UpdateAsync(PersonEntity person, CancellationToken ct)
    {
        context.PersonEntities.Update(person);
        return Task.CompletedTask;
    }

    public Task ApplySoftDeleteAsync(PersonEntity person, CancellationToken ct)
    {
        person.IsActive = false;
        person.DeleteDate = DateTime.UtcNow;
        person.UpdateDate = DateTime.UtcNow;
        context.PersonEntities.Update(person);
        return Task.CompletedTask;
    }
}
