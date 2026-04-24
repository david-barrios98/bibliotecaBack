using Application.Abstractions.Authors;
using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Authors;

public class AuthorRepository(AppDbContext dbContext) : IAuthorRepository
{
    public async Task AddAuthorAsync(AuthorEntity author, CancellationToken ct)
    {
        await dbContext.AuthorEntities.AddAsync(author, ct);
    }
    public async Task<AuthorEntity?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await dbContext.AuthorEntities
            .FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
    }

    public async Task<AuthorEntity?> GetAuthorWithBooksAsync(int id, CancellationToken ct)
    {
        return await dbContext.AuthorEntities
            .Include(x => x.Books) // Cargamos la relación 1-N
            .FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
    }

    public async Task UpdateAuthorAsync(AuthorEntity author, CancellationToken ct)
    {
        dbContext.AuthorEntities.Update(author);
        await Task.CompletedTask; // Para cumplir con la firma async
    }
}
