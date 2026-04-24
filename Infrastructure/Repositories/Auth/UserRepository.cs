using Application.Abstractions.Auth;
using Application.Common.Responses;
using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Auth;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<UserEntity?> GetActiveByUsernameAsync(string username, CancellationToken ct)
        => db.UserEntities.FirstOrDefaultAsync(x => x.IsActive && x.Username == username, ct);

    public async Task AddAsync(UserEntity user, CancellationToken ct)
        => await db.UserEntities.AddAsync(user, ct);

    public Task<UserEntity?> GetByIdAsync(int id, CancellationToken ct)
        => db.UserEntities.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> UsernameExistsAsync(string username, int? excludeUserId, CancellationToken ct)
        => db.UserEntities.AnyAsync(
            x => x.Username == username && (excludeUserId == null || x.Id != excludeUserId.Value),
            ct);

    public async Task<PagedResult<UserEntity>> GetPagedAsync(PaginationRequest pagination, string? search, CancellationToken ct)
    {
        var q = db.UserEntities.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(x => x.Username.Contains(search));

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderBy(x => x.Username)
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync(ct);

        return new PagedResult<UserEntity>
        {
            Items = items,
            TotalRecords = total,
            PageNumber = pagination.PageNumber,
            PageSize = pagination.PageSize
        };
    }
}

