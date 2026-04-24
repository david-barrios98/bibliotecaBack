using Api.Controllers.v1;
using Application.Common.Responses;
using Application.Common.Results;
using Application.DTOs.Loans;
using Application.Features.Books.Commands;
using Application.Features.Loans.Commands;
using Application.Features.Loans.Queries;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Test.Api.Controllers;

public class LoanControllerTests
{
    private static LoanController CreateController(IMediator mediator)
    {
        return new LoanController(mediator)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    public async Task CreateLoan_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<CreateLoanCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<LoanResponseDto>.Ok(new LoanResponseDto
            {
                Id = 1,
                BookId = 2,
                BookTitle = "T",
                PersonId = 10,
                FirstName = "B",
                LastName = "Test",
                LoanDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(7),
                Status = "Active"
            }));

        var result = await CreateController(mediator.Object).CreateLoan(
            new CreateLoanRequestDto
            {
                BookId = 2,
                PersonId = 10,
                LoanDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(7)
            },
            CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetLoans_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        var paged = new PagedResult<LoanResponseDto>
        {
            PageNumber = 1,
            PageSize = 10,
            TotalRecords = 0,
            Items = []
        };
        mediator.Setup(m => m.Send(It.IsAny<GetLoansQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(paged);

        var result = await CreateController(mediator.Object).GetLoans(new PaginationRequest(), null, null, searchTerm: null, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task ReturnBook_returns_ok()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<ReturnBookCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());

        var result = await CreateController(mediator.Object).ReturnBook(3, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }
}
