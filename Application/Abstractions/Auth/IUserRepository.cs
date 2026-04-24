using Application.Common.Responses;
using Domain.Entities;

namespace Application.Abstractions.Auth;

public interface IUserRepository
{
    Task<UserEntity?> GetActiveByUsernameAsync(string username, CancellationToken ct);
    Task AddAsync(UserEntity user, CancellationToken ct);

    Task<UserEntity?> GetByIdAsync(int id, CancellationToken ct);
    Task<bool> UsernameExistsAsync(string username, int? excludeUserId, CancellationToken ct);
    Task<PagedResult<UserEntity>> GetPagedAsync(PaginationRequest pagination, string? search, CancellationToken ct);
}

