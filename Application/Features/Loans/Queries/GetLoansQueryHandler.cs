using System;
using Application.Abstractions.Loans;
using Application.Common.Responses;
using Application.DTOs.Loans;
using MediatR;

namespace Application.Features.Loans.Queries
{
    public sealed class GetLoansQueryHandler(ILoanQueries queries)
        : IRequestHandler<GetLoansQuery, PagedResult<LoanResponseDto>>
    {
        public async Task<PagedResult<LoanResponseDto>> Handle(GetLoansQuery request, CancellationToken ct)
        {
            var result = await queries.GetLoansAsync(request, ct);

            return result;
        }
    }
}
