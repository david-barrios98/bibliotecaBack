namespace Application.Abstractions.Authors;

public interface IAuthorReadRepository
{
    Task<bool> ExistsAsync(int id, CancellationToken ct);
}

