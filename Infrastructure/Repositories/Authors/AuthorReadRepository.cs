using Application.Abstractions.Authors;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Authors;

public sealed class AuthorReadRepository(AppDbContext dbContext) : IAuthorReadRepository
{
    public Task<bool> ExistsAsync(int id, CancellationToken ct) =>
        dbContext.AuthorEntities.AnyAsync(a => a.Id == id, ct);
}

