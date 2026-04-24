using Api.Controllers.v1;
using Application.Common.Responses;
using Application.DTOs.Authors;
using Application.Features.Authors.Commands;
using Application.Features.Authors.Queries;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;

namespace Test.Api.Controllers;

public class AuthorControllerTests
{
    private static AuthorController CreateController(IMediator mediator)
    {
        return new AuthorController(mediator)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    public async Task GetAuthors_returns_ok_when_has_items()
    {
        var mediator = new Mock<IMediator>();
        var page = new PaginationRequest { PageNumber = 1, PageSize = 10 };
        var paged = new PagedResult<AuthorResponseDto>
        {
            PageNumber = 1,
            PageSize = 10,
            TotalRecords = 1,
            Items =
            [
                new AuthorResponseDto
                {
                    Id = 1,
                    Name = "A",
                    LastName = "B",
                    BirthDate = DateTime.UtcNow,
                    Country = "CO"
                }
            ]
        };
        mediator.Setup(m => m.Send(It.IsAny<GetAuthorsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(paged);

        var result = await CreateController(mediator.Object).GetAuthors(page, searchTerm: null, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetAuthorById_returns_ok_when_found()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetAuthorByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorResponseDto { Id = 2, Name = "N", LastName = "L", BirthDate = DateTime.UtcNow, Country = "CO" });

        var result = await CreateController(mediator.Object).GetAuthorById(2, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task CreateAuthor_returns_201()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<CreateAuthorCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorResponseDto { Id = 9, Name = "N", LastName = "L", BirthDate = DateTime.UtcNow, Country = "CO" });

        var c = CreateController(mediator.Object);
        var url = new Mock<IUrlHelper>();
        url.Setup(h => h.Action(It.IsAny<UrlActionContext>())).Returns("http://localhost/a");
        c.Url = url.Object;

        var result = await c.CreateAuthor(new AuthorRequestDto
        {
            Name = "N",
            LastName = "L",
            BirthDate = DateTime.UtcNow.AddYears(-20),
            CountryId = 1
        }, CancellationToken.None);

        result.Should().BeOfType<CreatedAtActionResult>();
    }

    [Fact]
    public async Task UpdateAuthor_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<UpdateAuthorCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await CreateController(mediator.Object).UpdateAuthor(1, new AuthorRequestDto
        {
            Name = "N",
            LastName = "L",
            BirthDate = DateTime.UtcNow.AddYears(-20),
            CountryId = 1
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task DeleteAuthor_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<DeleteAuthorCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await CreateController(mediator.Object).DeleteAuthor(3, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }
}
