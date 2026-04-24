using Application.DTOs.Users;
using FluentValidation;

namespace Application.Validators.Users;

public sealed class CreateUserValidator : AbstractValidator<CreateUserRequestDto>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("El username es obligatorio")
            .MaximumLength(100);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("El password es obligatorio")
            .MinimumLength(8).WithMessage("El password debe tener mínimo 8 caracteres")
            .MaximumLength(200);

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("El role es obligatorio")
            .MaximumLength(50);
    }
}

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserRequestDto>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.Username)
            .MaximumLength(100);

        RuleFor(x => x.Password)
            .MinimumLength(8).When(x => !string.IsNullOrWhiteSpace(x.Password))
            .MaximumLength(200);

        RuleFor(x => x.Role)
            .MaximumLength(50);
    }
}

