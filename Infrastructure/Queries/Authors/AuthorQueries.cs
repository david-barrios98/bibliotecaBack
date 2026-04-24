using Application.Abstractions.Authors;
using Application.Common.Responses;
using Application.DTOs.Authors;
using Domain.Entities;
using Dapper;
using Infrastructure.Persistences;

namespace Infrastructure.Queries.Authors;

public class AuthorQueries(UnitOfWork unitOfWork) : IAuthorQueries
{
    public async Task<AuthorEntity?> GetAuthorByIdAsync(int id, CancellationToken ct)
    {
        const string sql = """
                           SELECT 
                               a.Id,
                               a.Name,
                               a.LastName,
                               a.Email,
                               a.BirthDate,
                               a.CountryId,
                               a.Biography,
                               a.IsActive,
                               a.CreateDate,
                               a.UpdateDate,
                               a.DeleteDate,
                               c.Id,
                               c.Code,
                               c.Name,
                               c.IsActive,
                               c.CreateDate,
                               c.UpdateDate,
                               c.DeleteDate
                           FROM Author a WITH(NOLOCK)
                           INNER JOIN Countries c WITH(NOLOCK) ON a.CountryId = c.Id
                           WHERE a.Id = @Id AND a.IsActive = 1;
                           """;

        var rows = await unitOfWork.Connection.QueryAsync<AuthorEntity, CountryEntity, AuthorEntity>(
            new CommandDefinition(sql, new { Id = id }, unitOfWork.Transaction, cancellationToken: ct),
            map: (a, c) =>
            {
                a.Country = c;
                return a;
            },
            splitOn: "Id");

        return rows.SingleOrDefault();
    }

    public async Task<PagedResult<AuthorResponseDto>> GetAuthorsAsync(PaginationRequest request, string? searchTerm, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        var filters = new List<string> { "a.IsActive = 1" };

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            filters.Add("(a.Name LIKE @Search OR a.LastName LIKE @Search OR a.Email LIKE @Search OR c.Name LIKE @Search OR c.Code LIKE @Search)");
            parameters.Add("Search", $"%{searchTerm}%");
        }

        var whereClause = string.Join(" AND ", filters);

        string countSql = $"""
                            SELECT COUNT(1)
                            FROM Author a WITH(NOLOCK)
                            INNER JOIN Countries c WITH(NOLOCK) ON a.CountryId = c.Id
                            WHERE {whereClause};
                            """;

        string dataSql = $"""
                           SELECT 
                               a.Id, 
                               a.Name, 
                               a.LastName,
                               a.Email,
                               a.BirthDate,
                               a.CountryId,
                               c.Code as CountryCode,
                               c.Name as Country,
                               a.Biography
                           FROM Author a WITH(NOLOCK)
                           INNER JOIN Countries c WITH(NOLOCK) ON a.CountryId = c.Id
                           WHERE {whereClause}
                           ORDER BY a.LastName, a.Name 
                           OFFSET @Offset ROWS 
                           FETCH NEXT @PageSize ROWS ONLY;
                           """;

        var totalRecords = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

        var offset = (request.PageNumber - 1) * request.PageSize;
        parameters.Add("Offset", offset);
        parameters.Add("PageSize", request.PageSize);

        var authors = await unitOfWork.Connection.QueryAsync<AuthorResponseDto>(
            new CommandDefinition(dataSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

        return new PagedResult<AuthorResponseDto>
        {
            Items = authors.ToList(),
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }
}
