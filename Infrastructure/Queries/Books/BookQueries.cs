using Application.Abstractions.Books;
using Application.Common.Responses;
using Application.DTOs.Books;
using Domain.Entities;
using Dapper;
using Infrastructure.Persistences;

namespace Infrastructure.Queries.Books;

public sealed class BookQueries(UnitOfWork unitOfWork) : IBookQueries
{
    public async Task<BookEntity?> GetBookByIdAsync(int id, CancellationToken ct)
    {
        const string sql = """
                           SELECT 
                               b.Id,
                               b.Title,
                               b.NumberOfPages,
                               b.PublishedDate,
                               b.CoverImagePath,
                               b.AuthorId,
                               b.GenderId,
                               b.IsActive,
                               b.CreateDate,
                               b.UpdateDate,
                               b.DeleteDate,
                               g.Id,
                               g.Name,
                               g.IsActive,
                               g.CreateDate,
                               g.UpdateDate,
                               g.DeleteDate,
                               a.Id,
                               a.Name,
                               a.LastName
                           FROM Books b WITH(NOLOCK)
                           INNER JOIN Genders g WITH(NOLOCK) ON b.GenderId = g.Id
                           INNER JOIN Author a WITH(NOLOCK) ON b.AuthorId = a.Id
                           WHERE b.Id = @Id AND b.IsActive = 1;
                           """;

        BookEntity? mapped = null;
        await unitOfWork.Connection.QueryAsync<BookEntity, GenderEntity, AuthorEntity, BookEntity>(
            new CommandDefinition(sql, new { Id = id }, unitOfWork.Transaction, cancellationToken: ct),
            map: (b, g, a) =>
            {
                b.Gender = g;
                b.Author = a;
                mapped = b;
                return b;
            },
            splitOn: "Id,Id");

        return mapped;
    }

    public async Task<IReadOnlyList<BookCopyResponseDto>> GetBookCopiesForBookAsync(int bookId, CancellationToken ct)
    {
        const string sql = """
                           SELECT c.Id,
                                  c.BookId,
                                  c.CopyNumber,
                                  c.CopyCode
                           FROM BookCopies c WITH (NOLOCK)
                           INNER JOIN Books b WITH (NOLOCK) ON b.Id = c.BookId
                           WHERE c.BookId = @BookId
                             AND c.IsActive = 1
                             AND b.IsActive = 1
                           ORDER BY c.CopyNumber;
                           """;

        var rows = await unitOfWork.Connection.QueryAsync<BookCopyResponseDto>(
            new CommandDefinition(sql, new { BookId = bookId }, unitOfWork.Transaction, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<PagedResult<BookResponseDto>> GetBooksAsync(
        PaginationRequest request,
        int? authorId,
        string? searchTerm,
        CancellationToken ct)
    {
        var whereClause = new List<string> { "b.IsActive = 1" };
        var parameters = new DynamicParameters();
        parameters.Add("Offset", (request.PageNumber - 1) * request.PageSize);
        parameters.Add("PageSize", request.PageSize);

        if (authorId.HasValue)
        {
            whereClause.Add("b.AuthorId = @AuthorId");
            parameters.Add("AuthorId", authorId);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            whereClause.Add("(b.Title LIKE @Search OR a.Name LIKE @Search OR a.LastName LIKE @Search OR g.Name LIKE @Search)");
            parameters.Add("Search", $"%{searchTerm}%");
        }

        string filter = string.Join(" AND ", whereClause);

        string countSql = $"""
                            SELECT COUNT(1)
                            FROM Books b WITH(NOLOCK)
                            INNER JOIN Genders g WITH(NOLOCK) ON b.GenderId = g.Id
                            INNER JOIN Author a WITH(NOLOCK) ON b.AuthorId = a.Id
                            WHERE {filter}
                            """;

        var totalRecords = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

        string dataSql = $"""
                          SELECT 
                          b.Id, 
                          b.Title, 
                          g.Name as Gender, 
                          ISNULL(b.CoverImagePath, N'') as CoverUrl,
                          b.AuthorId,
                          LTRIM(RTRIM(CONCAT(ISNULL(a.Name, N''), N' ', ISNULL(a.LastName, N'')))) as AuthorName,
                          c.CopyNumber,
                          c.CopyCode
                          FROM Books b WITH(NOLOCK)
                          INNER JOIN Genders g WITH(NOLOCK) ON b.GenderId = g.Id
                          INNER JOIN Author a WITH(NOLOCK) ON b.AuthorId = a.Id
                          OUTER APPLY (
                              SELECT TOP (1) bc.CopyNumber, bc.CopyCode
                              FROM BookCopies bc WITH(NOLOCK)
                              WHERE bc.BookId = b.Id AND bc.IsActive = 1
                              ORDER BY bc.CopyNumber ASC
                          ) c
                          WHERE {filter}
                          ORDER BY b.Title
                          OFFSET @Offset ROWS 
                          FETCH NEXT @PageSize ROWS ONLY;
                          """;

        var books = await unitOfWork.Connection.QueryAsync<BookResponseDto>(
            new CommandDefinition(dataSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

        return new PagedResult<BookResponseDto>
        {
            Items = books.ToList(),
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }
}
