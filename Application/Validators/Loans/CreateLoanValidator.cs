using Application.DTOs.Loans;
using FluentValidation;

namespace Application.Validators.Loans;

public sealed class CreateLoanValidator : AbstractValidator<CreateLoanRequestDto>
{
    public CreateLoanValidator()
    {
        RuleFor(x => x.BookId).GreaterThan(0);
        RuleFor(x => x.PersonId).GreaterThan(0);
        RuleFor(x => x.LoanDate).NotEmpty();
        RuleFor(x => x.DueDate).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.LoanDate <= x.DueDate)
            .WithMessage("La fecha de préstamo no puede ser posterior a la fecha de entrega.");
    }
}
