using System;
using System.Collections.Generic;
using System.Text;
using Application.Common.Responses;
using Application.DTOs.Loans;
using MediatR;

namespace Application.Features.Loans.Queries
{
    public record GetLoansQuery(
        PaginationRequest Pagination,
        string? Status,
        int? BookId,
        string? SearchTerm) : IRequest<PagedResult<LoanResponseDto>>;
}
