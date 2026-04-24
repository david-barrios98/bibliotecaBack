using Application.Abstractions.Authors;
using Application.Common.Responses;
using Application.DTOs.Authors;
using Application.Features.Authors.Queries;
using Domain.Entities;
using FluentAssertions;
using Moq;

namespace Test.Application.Authors;

public class AuthorQueryHandlerTests
{
    [Fact]
    public async Task GetAuthorById_returns_null_when_missing()
    {
        var q = new Mock<IAuthorQueries>(MockBehavior.Strict);
        q.Setup(x => x.GetAuthorByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync((AuthorEntity?)null);

        var h = new GetAuthorByIdHandler(q.Object);
        var r = await h.Handle(new GetAuthorByIdQuery(3), CancellationToken.None);

        r.Should().BeNull();
    }

    [Fact]
    public async Task GetAuthorById_maps_entity()
    {
        var entity = new AuthorEntity
        {
            Id = 1,
            Name = "N",
            LastName = "L",
            BirthDate = new DateTime(1970, 1, 1),
            CountryId = 1,
            Country = new CountryEntity { Id = 1, Code = "CO", Name = "CO" },
            Biography = "bio"
        };
        var q = new Mock<IAuthorQueries>(MockBehavior.Strict);
        q.Setup(x => x.GetAuthorByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

        var h = new GetAuthorByIdHandler(q.Object);
        var r = await h.Handle(new GetAuthorByIdQuery(1), CancellationToken.None);

        r.Should().NotBeNull();
        r!.Name.Should().Be("N");
        r.LastName.Should().Be("L");
    }

    [Fact]
    public async Task GetAuthors_delegates_to_queries()
    {
        var paged = new PagedResult<AuthorResponseDto>
        {
            PageNumber = 1,
            PageSize = 10,
            TotalRecords = 0,
            Items = []
        };
        var pagination = new PaginationRequest { PageNumber = 1, PageSize = 10 };
        var q = new Mock<IAuthorQueries>(MockBehavior.Strict);
        q.Setup(x => x.GetAuthorsAsync(pagination, searchTerm: null, It.IsAny<CancellationToken>())).ReturnsAsync(paged);

        var h = new GetAuthorsHandler(q.Object);
        var r = await h.Handle(new GetAuthorsQuery(pagination, SearchTerm: null), CancellationToken.None);

        r.Should().BeSameAs(paged);
    }
}
