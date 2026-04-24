using System;
using System.Collections.Generic;
using System.Text;
using Application.Common.Responses;
using Application.DTOs.Loans;
using Application.Features.Loans.Queries;

namespace Application.Abstractions.Loans
{
    public interface ILoanQueries
    {
        Task<PagedResult<LoanResponseDto>> GetLoansAsync(GetLoansQuery request, CancellationToken ct);
        Task<LoanResponseDto?> GetLoanByIdAsync(int id, CancellationToken ct);
    }
}
