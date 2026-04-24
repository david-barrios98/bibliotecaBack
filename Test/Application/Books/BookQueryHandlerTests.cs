using Application.Abstractions.Books;
using Application.Common.Interfaces;
using Application.Common.Responses;
using Application.DTOs.Books;
using Application.Features.Books.Queries;
using Domain.Entities;
using FluentAssertions;
using Moq;

namespace Test.Application.Books;

public class BookQueryHandlerTests
{
    [Fact]
    public async Task GetBookById_returns_null_when_not_found()
    {
        var q = new Mock<IBookQueries>(MockBehavior.Strict);
        q.Setup(x => x.GetBookByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((BookEntity?)null);

        var files = new Mock<IFileService>(MockBehavior.Strict);
        var h = new GetBookByIdHandler(q.Object, files.Object);
        var r = await h.Handle(new GetBookByIdQuery(1), CancellationToken.None);
        r.Should().BeNull();
    }

    [Fact]
    public async Task GetBookById_maps_entity()
    {
        var book = new BookEntity
        {
            Id = 2,
            Title = "T",
            GenderId = 1,
            Gender = new GenderEntity { Id = 1, Name = "G" },
            NumberOfPages = 1,
            PublishedDate = DateTime.UtcNow,
            AuthorId = 3,
            Author = new AuthorEntity
            {
                Name = "A",
                LastName = "B"
            }
        };
        var q = new Mock<IBookQueries>(MockBehavior.Strict);
        q.Setup(x => x.GetBookByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        q.Setup(x => x.GetBookCopiesForBookAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BookCopyResponseDto> { new(10, 2, 1, "BC-0001") });

        var files = new Mock<IFileService>(MockBehavior.Strict);
        files.Setup(f => f.GetFullUrl(It.IsAny<string?>())).Returns("http://localhost/cover.jpg");

        var h = new GetBookByIdHandler(q.Object, files.Object);
        var r = await h.Handle(new GetBookByIdQuery(2), CancellationToken.None);

        r.Should().NotBeNull();
        r!.Id.Should().Be(2);
        r.Title.Should().Be("T");
        r.GenderId.Should().Be(1);
        r.Gender.Should().Be("G");
        r.NumberOfPages.Should().Be(1);
        r.CoverUrl.Should().Be("http://localhost/cover.jpg");
        r.Copies.Should().ContainSingle().Which.CopyCode.Should().Be("BC-0001");
    }

    [Fact]
    public async Task GetBooks_delegates_to_queries()
    {
        var paged = new PagedResult<BookResponseDto>
        {
            PageNumber = 1,
            PageSize = 5,
            TotalRecords = 0,
            Items = []
        };
        var q = new Mock<IBookQueries>(MockBehavior.Strict);
        var pagination = new PaginationRequest { PageNumber = 1, PageSize = 5 };
        q.Setup(x => x.GetBooksAsync(pagination, 7, "x", It.IsAny<CancellationToken>())).ReturnsAsync(paged);

        var h = new GetBooksHandler(q.Object, Mock.Of<IFileService>());
        var r = await h.Handle(new GetBooksQuery(pagination, 7, "x"), CancellationToken.None);

        r.PageNumber.Should().Be(paged.PageNumber);
        r.PageSize.Should().Be(paged.PageSize);
        r.TotalRecords.Should().Be(paged.TotalRecords);
        r.Items.Should().BeEmpty();
    }
}
