using Application.Abstractions.Reports;
using Application.DTOs.Reports;
using Dapper;
using Infrastructure.Persistences;
using System.Linq;

namespace Infrastructure.Queries.Reports;

public sealed class ReportQueries(UnitOfWork unitOfWork) : IReportQueries
{
    public async Task<List<AuthorBookReportDto>> GetAuthorsBookSummaryAsync(CancellationToken ct)
    {
        const string sql = """
                           WITH BookAgg AS (
                               SELECT
                                   b.AuthorId,
                                   COUNT(1) AS BookCount,
                                   COALESCE(SUM(b.NumberOfPages), 0) AS TotalPages,
                                   COALESCE(AVG(CAST(b.NumberOfPages AS float)), 0) AS AvgPages
                               FROM Books b WITH(NOLOCK)
                               WHERE b.IsActive = 1
                               GROUP BY b.AuthorId
                           ),
                           CopyAgg AS (
                               SELECT
                                   b.AuthorId,
                                   COUNT(bc.Id) AS CopyCount
                               FROM Books b WITH(NOLOCK)
                               LEFT JOIN BookCopies bc WITH(NOLOCK) ON bc.BookId = b.Id AND bc.IsActive = 1
                               WHERE b.IsActive = 1
                               GROUP BY b.AuthorId
                           )
                           SELECT
                               a.Id AS AuthorId,
                               a.Name,
                               a.LastName,
                               COALESCE(ba.BookCount, 0) AS BookCount,
                               COALESCE(ca.CopyCount, 0) AS CopyCount,
                               COALESCE(ba.TotalPages, 0) AS TotalPages,
                               COALESCE(ba.AvgPages, 0) AS AvgPages
                           FROM Author a WITH(NOLOCK)
                           LEFT JOIN BookAgg ba ON ba.AuthorId = a.Id
                           LEFT JOIN CopyAgg ca ON ca.AuthorId = a.Id
                           WHERE a.IsActive = 1
                           ORDER BY a.LastName, a.Name;
                           """;

        var result = await unitOfWork.Connection.QueryAsync<AuthorBookReportDto>(
            new CommandDefinition(sql, transaction: unitOfWork.Transaction, cancellationToken: ct));

        // Defensa por si el endpoint corre contra otra vista/entorno con datos duplicados:
        // consolidamos por AuthorId antes de devolver.
        return result
            .GroupBy(x => x.AuthorId)
            .Select(g =>
            {
                var first = g.First();
                first.BookCount = g.Max(x => x.BookCount);
                first.CopyCount = g.Max(x => x.CopyCount);
                first.TotalPages = g.Max(x => x.TotalPages);
                first.AvgPages = g.Max(x => x.AvgPages);
                return first;
            })
            .ToList();
    }

    public async Task<SummaryReportDto> GetSummaryAsync(CancellationToken ct)
    {
        const string sqlTopAuthors = @"
            SELECT TOP 5 a.Name + ' ' + a.LastName as AuthorName, SUM(b.NumberOfPages) as TotalPages
            FROM Author a WITH(NOLOCK)
            INNER JOIN Books b WITH(NOLOCK) ON a.Id = b.AuthorId AND b.IsActive = 1
            WHERE a.IsActive = 1
            GROUP BY a.Id, a.Name, a.LastName
            ORDER BY TotalPages DESC";

        const string sqlNoBooks = @"
            SELECT a.Name + ' ' + a.LastName as AuthorName
            FROM Author a WITH(NOLOCK)
            LEFT JOIN Books b WITH(NOLOCK) ON a.Id = b.AuthorId
            WHERE a.IsActive = 1 AND b.Id IS NULL";

        const string sqlStats = @"SELECT AVG(CAST(NumberOfPages AS FLOAT)) FROM Books WHERE IsActive = 1";

        const string sqlCountByAuthor = @"
            SELECT a.Name + ' ' + a.LastName as AuthorName, COUNT(b.Id) as BookCount
            FROM Author a WITH(NOLOCK)
            LEFT JOIN Books b WITH(NOLOCK) ON a.Id = b.AuthorId AND b.IsActive = 1
            WHERE a.IsActive = 1
            GROUP BY a.Id, a.Name, a.LastName
            ORDER BY BookCount DESC";

        return new SummaryReportDto
        {
            TopAuthorsByPages = await unitOfWork.Connection.QueryAsync<TopAuthorDto>(sqlTopAuthors, transaction: unitOfWork.Transaction),
            AuthorsWithoutBooks = await unitOfWork.Connection.QueryAsync<AuthorNoBooksDto>(sqlNoBooks, transaction: unitOfWork.Transaction),
            AveragePagesPerBook = await unitOfWork.Connection.ExecuteScalarAsync<double>(sqlStats, transaction: unitOfWork.Transaction),
            BooksCountByAuthor = await unitOfWork.Connection.QueryAsync<AuthorBookCountDto>(sqlCountByAuthor, transaction: unitOfWork.Transaction)
        };
    }
}

