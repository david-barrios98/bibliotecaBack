using Application.DTOs.Books;
using FluentValidation;

namespace Application.Validators.Books;

public sealed class CreateBookValidator : AbstractValidator<CreateBookRequestDto>
{
    public CreateBookValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título es obligatorio")
            .MaximumLength(200);

        RuleFor(x => x.NumberOfPages)
            .GreaterThan(0).WithMessage("El número de páginas debe ser mayor que 0");

        RuleFor(x => x.AuthorId)
            .GreaterThan(0).WithMessage("El autor es obligatorio");

        RuleFor(x => x.GenderId)
            .GreaterThan(0).WithMessage("El género es obligatorio");

        RuleFor(x => x.PublishedDate)
            .Must(BookPublishedDateRules.IsNotAfterUtcNow)
            .WithMessage("La fecha de publicación no puede ser posterior a la fecha actual.");
    }
}

