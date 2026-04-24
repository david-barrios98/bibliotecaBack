using Api.Controllers.v1;
using Api.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Test.Api.Helpers;

public class BaseControllerTests
{
    private sealed class Harness : BaseController
    {
        public IActionResult ProxySuccess<T>(T data) => Success(data);

        public IActionResult ProxySuccessOrNotFound<T>(T? data) => SuccessOrNotFound(data);
    }

    private static Harness Create()
    {
        return new Harness { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
    }

    [Fact]
    public void Success_returns_Ok_wrapped_response()
    {
        var c = Create();
        var result = c.ProxySuccess("ok");

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public void SuccessOrNotFound_returns_NotFound_for_null()
    {
        var c = Create();
        var result = c.ProxySuccessOrNotFound<string>(null);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public void SuccessOrNotFound_returns_NotFound_for_empty_sequence()
    {
        var c = Create();
        var result = c.ProxySuccessOrNotFound(new List<int>());

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public void AuthorController_inherits_BaseController()
    {
        typeof(AuthorController).Should().BeAssignableTo<BaseController>();
    }
}
