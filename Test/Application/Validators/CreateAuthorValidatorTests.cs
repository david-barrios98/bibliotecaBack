using Application.DTOs.Authors;
using Application.Validators.Authors;
using FluentAssertions;

namespace Test.Application.Validators;

public class CreateAuthorValidatorTests
{
    [Fact]
    public void Should_fail_when_birthdate_is_in_future()
    {
        var validator = new CreateAuthorValidator();
        var dto = new AuthorRequestDto
        {
            Name = "A",
            LastName = "B",
            BirthDate = DateTime.UtcNow.AddDays(1),
            CountryId = 1,
            Biography = null
        };

        var result = validator.Validate(dto);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(AuthorRequestDto.BirthDate));
    }
}

