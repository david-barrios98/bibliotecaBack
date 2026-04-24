using Application.DTOs.Books;
using FluentValidation;

namespace Application.Validators.Books;

public sealed class AddBookCopyValidator : AbstractValidator<AddBookCopyRequestDto>
{
    public AddBookCopyValidator()
    {
        RuleFor(x => x.CopyCode)
            .NotEmpty()
            .MaximumLength(50);
    }
}
