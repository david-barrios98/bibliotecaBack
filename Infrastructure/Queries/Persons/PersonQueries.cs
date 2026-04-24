using Application.Abstractions.Persons;
using Application.Common.Responses;
using Application.DTOs.Persons;
using Dapper;
using Infrastructure.Persistences;

namespace Infrastructure.Queries.Persons;

public sealed class PersonQueries(UnitOfWork unitOfWork) : IPersonQueries
{
    public async Task<PagedResult<PersonResponseDto>> GetPersonsAsync(PaginationRequest pagination, string? searchTerm, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        var filters = new List<string> { "p.IsActive = 1" };

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            filters.Add(
                "(p.FirstName LIKE @Search OR p.LastName LIKE @Search OR p.Email LIKE @Search OR p.Phone LIKE @Search OR p.Address LIKE @Search)");
            parameters.Add("Search", $"%{searchTerm}%");
        }

        var whereClause = string.Join(" AND ", filters);

        var countSql = $"""
                        SELECT COUNT(1)
                        FROM Persons p WITH(NOLOCK)
                        WHERE {whereClause}
                        """;

        var totalRecords = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

        parameters.Add("Offset", (pagination.PageNumber - 1) * pagination.PageSize);
        parameters.Add("PageSize", pagination.PageSize);

        var dataSql = $"""
                       SELECT
                         p.Id,
                         p.FirstName,
                         p.LastName,
                         p.Address,
                         p.Email,
                         p.Phone
                       FROM Persons p WITH(NOLOCK)
                       WHERE {whereClause}
                       ORDER BY p.LastName, p.FirstName
                       OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
                       """;

        var persons = await unitOfWork.Connection.QueryAsync<PersonResponseDto>(
            new CommandDefinition(dataSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

        return new PagedResult<PersonResponseDto>
        {
            Items = persons.ToList(),
            PageNumber = pagination.PageNumber,
            PageSize = pagination.PageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<PersonResponseDto?> GetPersonByIdAsync(int id, CancellationToken ct)
    {
        const string sql = """
                           SELECT
                             p.Id,
                             p.FirstName,
                             p.LastName,
                             p.Address,
                             p.Email,
                             p.Phone
                           FROM Persons p WITH(NOLOCK)
                           WHERE p.Id = @Id AND p.IsActive = 1
                           """;

        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<PersonResponseDto>(
            new CommandDefinition(sql, new { Id = id }, unitOfWork.Transaction, cancellationToken: ct));
    }
}

