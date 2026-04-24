using Api.Controllers.v1;
using Application.Abstractions.Reports;
using Application.DTOs.Reports;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Test.Api.Controllers;

public class ReportControllerTests
{
    [Fact]
    public async Task AuthorsBooksSummary_returns_ok_when_has_rows()
    {
        var queries = new Mock<IReportQueries>(MockBehavior.Strict);
        queries.Setup(q => q.GetAuthorsBookSummaryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new AuthorBookReportDto()]);

        var c = new ReportController(queries.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await c.GetAuthorsBooksSummary(CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task TotalSummary_returns_ok()
    {
        var queries = new Mock<IReportQueries>(MockBehavior.Strict);
        queries.Setup(q => q.GetSummaryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SummaryReportDto());

        var c = new ReportController(queries.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await c.GetSummary(CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }
}
