using Application.DTOs.Books;
using Application.Validators.Books;
using FluentAssertions;

namespace Test.Application.Validators;

public class UpdateBookValidatorTests
{
    [Fact]
    public void Should_fail_when_published_date_is_in_the_future()
    {
        var validator = new UpdateBookValidator();
        var dto = new UpdateBookRequestDto
        {
            Title = "Ok",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow.AddDays(1),
            GenderId = 1,
            AuthorId = 1
        };

        var result = validator.Validate(dto);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateBookRequestDto.PublishedDate));
    }
}
