using Application.DTOs.Loans;
using MediatR;

using Application.Common.Results;
using Application.DTOs.Loans;
using MediatR;

namespace Application.Features.Loans.Commands;

public sealed record CreateLoanCommand(
    int BookId,
    int PersonId,
    DateTime LoanDate,
    DateTime DueDate) : IRequest<Result<LoanResponseDto>>;
