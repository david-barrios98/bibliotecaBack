using Api.Controllers.v1;
using Application.Common.Responses;
using Application.DTOs.Books;
using Application.Features.Books.Commands;
using Application.Features.Books.Queries;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;

namespace Test.Api.Controllers;

public class BookControllerTests
{
    private static BookController CreateController(IMediator mediator)
    {
        return new BookController(mediator)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    public async Task GetBooks_returns_ok_with_items()
    {
        var mediator = new Mock<IMediator>();
        var paged = new PagedResult<BookResponseDto>
        {
            PageNumber = 1,
            PageSize = 5,
            TotalRecords = 1,
            Items = [new BookResponseDto(1, "T", "G", "", 2, "A B", 1, "BC-0001")]
        };
        mediator.Setup(m => m.Send(It.IsAny<GetBooksQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(paged);

        var result = await CreateController(mediator.Object).GetBooks(new PaginationRequest(), null, null, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetBookById_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetBookByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BookDetailResponseDto(1, "T", "G", 1, 120, DateTime.UtcNow, "", 1, "X", []));

        var result = await CreateController(mediator.Object).GetBookById(1, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task CreateBook_returns_201()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<CreateBookCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BookResponseDto(5, "T", "G", "url", 1, "A", null, null));

        var c = CreateController(mediator.Object);
        var url = new Mock<IUrlHelper>();
        url.Setup(h => h.Action(It.IsAny<UrlActionContext>())).Returns("http://localhost/b");
        c.Url = url.Object;

        var result = await c.CreateBook(new CreateBookRequestDto
        {
            Title = "T",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow,
            GenderId = 1,
            AuthorId = 1
        }, CancellationToken.None);

        result.Should().BeOfType<CreatedAtActionResult>();
    }

    [Fact]
    public async Task UpdateBook_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<UpdateBookCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await CreateController(mediator.Object).UpdateBook(1, new UpdateBookRequestDto
        {
            Title = "T",
            NumberOfPages = 1,
            PublishedDate = DateTime.UtcNow,
            GenderId = 1,
            AuthorId = 1
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task DeleteBook_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<DeleteBookCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await CreateController(mediator.Object).DeleteBook(2, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }
}
