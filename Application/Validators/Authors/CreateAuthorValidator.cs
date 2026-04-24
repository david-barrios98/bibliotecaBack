using Application.DTOs.Authors;
using FluentValidation;

namespace Application.Validators.Authors
{
    public class CreateAuthorValidator : AbstractValidator<AuthorRequestDto>
    {
        public CreateAuthorValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("El nombre es obligatorio")
                .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("El apellido es obligatorio")
                .MaximumLength(100).WithMessage("El apellido no puede superar los 100 caracteres");

            RuleFor(x => x.Email)
                .EmailAddress().WithMessage("El email no tiene un formato válido")
                .MaximumLength(200).WithMessage("El email no puede superar los 200 caracteres")
                .When(x => !string.IsNullOrWhiteSpace(x.Email));

            RuleFor(x => x.BirthDate)
                .NotEmpty().WithMessage("La fecha de nacimiento es obligatoria")
                .LessThan(DateTime.Now).WithMessage("La fecha de nacimiento debe ser menor a la fecha actual");

            RuleFor(x => x.CountryId)
                .GreaterThan(0).WithMessage("El CountryId es obligatorio y debe ser mayor a 0.");

            RuleFor(x => x.Biography)
                .MaximumLength(500).WithMessage("La biografía no puede superar los 500 caracteres");
        }
    }
}
