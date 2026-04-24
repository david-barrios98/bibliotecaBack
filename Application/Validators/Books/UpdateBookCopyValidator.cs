using Application.DTOs.Books;
using FluentValidation;

namespace Application.Validators.Books;

public sealed class UpdateBookCopyValidator : AbstractValidator<UpdateBookCopyRequestDto>
{
    public UpdateBookCopyValidator()
    {
        RuleFor(x => x.CopyCode)
            .NotEmpty()
            .MaximumLength(50);
    }
}
