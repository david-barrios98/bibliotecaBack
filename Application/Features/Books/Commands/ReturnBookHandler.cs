using System;
using System.Collections.Generic;
using System.Text;
using Application.Abstractions;
using Application.Abstractions.Loans;
using Application.Common.Results;
using MediatR;

namespace Application.Features.Books.Commands
{
    public sealed class ReturnBookHandler(
        ILoanRepository loanRepo,
        IUnitOfWork uow) : IRequestHandler<ReturnBookCommand, Result>
    {
        public async Task<Result> Handle(ReturnBookCommand request, CancellationToken ct)
        {
            var loan = await loanRepo.GetByIdAsync(request.Id, ct);

            if (loan == null)
                return Result.NotFound("El préstamo no existe.");

            if (loan.ReturnDate != null)
                return Result.Conflict("Este libro ya fue devuelto anteriormente.");

            loan.ReturnDate = DateTime.UtcNow;
            loan.Status = "Returned";

            await uow.BeginAsync(ct);
            try
            {
                await loanRepo.UpdateAsync(loan, ct);
                await uow.CommitAsync(ct);
            }
            catch
            {
                await uow.RollbackAsync(ct);
                throw;
            }

            return Result.Ok();
        }
    }
}
