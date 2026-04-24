using System;
using System.Collections.Generic;
using System.Text;
using Application.Abstractions.Loans;
using Application.Common.Responses;
using Application.DTOs.Loans;
using Application.Features.Loans.Queries;
using Dapper;
using Infrastructure.Persistences;

namespace Infrastructure.Queries.Loans
{
    public class LoanQueries(UnitOfWork unitOfWork) : ILoanQueries
    {
        public async Task<PagedResult<LoanResponseDto>> GetLoansAsync(GetLoansQuery request, CancellationToken ct)
        {
            var parameters = new DynamicParameters();
            var filters = new List<string> { "l.IsActive = 1" };

            if (!string.IsNullOrEmpty(request.Status))
            {
                filters.Add("l.Status = @Status");
                parameters.Add("Status", request.Status);
            }

            if (request.BookId.HasValue)
            {
                filters.Add("l.BookId = @BookId");
                parameters.Add("BookId", request.BookId);
            }

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                filters.Add("(b.Title LIKE @Search OR p.FirstName LIKE @Search OR p.LastName LIKE @Search)");
                parameters.Add("Search", $"%{request.SearchTerm}%");
            }

            string whereClause = string.Join(" AND ", filters);

            string countSql = $@"SELECT COUNT(1) FROM Loan l WHERE {whereClause}";

            var totalRecords = await unitOfWork.Connection.ExecuteScalarAsync<int>(
                new CommandDefinition(countSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

            string dataSql = $"""
                              SELECT 
                              l.Id, 
                              l.BookId, 
                              b.Title as BookTitle, 
                              l.PersonId,
                              l.BookCopyId,
                              bc.CopyNumber,
                              bc.CopyCode,
                              p.FirstName,
                              p.LastName,
                              l.LoanDate, 
                              l.DueDate, 
                              l.ReturnDate, 
                              l.Status
                              FROM Loan l WITH(NOLOCK)
                              INNER JOIN Books b WITH(NOLOCK) ON l.BookId = b.Id
                              INNER JOIN Persons p WITH(NOLOCK) ON l.PersonId = p.Id
                              LEFT JOIN BookCopies bc WITH(NOLOCK) ON bc.Id = l.BookCopyId
                              WHERE {whereClause}
                              ORDER BY l.LoanDate DESC
                              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
                              """;

            parameters.Add("Offset", (request.Pagination.PageNumber - 1) * request.Pagination.PageSize);
            parameters.Add("PageSize", request.Pagination.PageSize);

            var loans = await unitOfWork.Connection.QueryAsync<LoanResponseDto>(
                new CommandDefinition(dataSql, parameters, unitOfWork.Transaction, cancellationToken: ct));

            return new PagedResult<LoanResponseDto>
            {
                Items = loans.ToList(),
                PageNumber = request.Pagination.PageNumber,
                PageSize = request.Pagination.PageSize,
                TotalRecords = totalRecords
            };
        }

        public async Task<LoanResponseDto?> GetLoanByIdAsync(int id, CancellationToken ct)
        {
            const string sql = """
                               SELECT 
                                   l.Id,
                                   l.BookId,
                                   b.Title as BookTitle,
                                   l.PersonId,
                                   l.BookCopyId,
                                   bc.CopyNumber,
                                   bc.CopyCode,
                                   p.FirstName,
                                   p.LastName,
                                   l.LoanDate,
                                   l.DueDate,
                                   l.ReturnDate,
                                   l.Status
                               FROM Loan l WITH(NOLOCK)
                               INNER JOIN Books b WITH(NOLOCK) ON l.BookId = b.Id
                               INNER JOIN Persons p WITH(NOLOCK) ON l.PersonId = p.Id
                               LEFT JOIN BookCopies bc WITH(NOLOCK) ON bc.Id = l.BookCopyId
                               WHERE l.Id = @Id AND l.IsActive = 1
                               """;

            return await unitOfWork.Connection.QuerySingleOrDefaultAsync<LoanResponseDto>(
                new CommandDefinition(sql, new { Id = id }, unitOfWork.Transaction, cancellationToken: ct));
        }
    }
}
