using Application.DTOs.Books;
using Application.Validators.Books;
using FluentAssertions;

namespace Test.Application.Validators;

public class CreateBookValidatorTests
{
    [Fact]
    public void Should_fail_when_title_is_empty()
    {
        var validator = new CreateBookValidator();
        var dto = new CreateBookRequestDto
        {
            Title = "",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow.AddDays(-1),
            GenderId = 1,
            AuthorId = 1
        };

        var result = validator.Validate(dto);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateBookRequestDto.Title));
    }

    [Fact]
    public void Should_fail_when_pages_is_not_positive()
    {
        var validator = new CreateBookValidator();
        var dto = new CreateBookRequestDto
        {
            Title = "Ok",
            NumberOfPages = 0,
            PublishedDate = DateTime.UtcNow.AddDays(-1),
            GenderId = 1,
            AuthorId = 1
        };

        var result = validator.Validate(dto);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateBookRequestDto.NumberOfPages));
    }

    [Fact]
    public void Should_fail_when_published_date_is_in_the_future()
    {
        var validator = new CreateBookValidator();
        var dto = new CreateBookRequestDto
        {
            Title = "Ok",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow.AddDays(1),
            GenderId = 1,
            AuthorId = 1
        };

        var result = validator.Validate(dto);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateBookRequestDto.PublishedDate));
    }
}

