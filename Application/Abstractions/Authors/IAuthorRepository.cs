using Domain.Entities;

namespace Application.Abstractions.Authors;

public interface IAuthorRepository
{
    Task AddAuthorAsync(AuthorEntity author, CancellationToken ct);
    Task<AuthorEntity?> GetByIdAsync(int id, CancellationToken ct);
    Task<AuthorEntity?> GetAuthorWithBooksAsync(int id, CancellationToken ct);
    Task UpdateAuthorAsync(AuthorEntity author, CancellationToken ct);
}
