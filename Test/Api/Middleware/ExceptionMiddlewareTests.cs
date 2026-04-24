using Api.Middlewares;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using Application.Common.Exceptions;

namespace Test.Api.Middleware;

public class ExceptionMiddlewareTests
{
    [Fact]
    public async Task Writes_json_when_response_is_404_and_has_not_started()
    {
        RequestDelegate next = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        };
        var env = Mock.Of<IWebHostEnvironment>();
        var middleware = new ExceptionMiddleware(next, env);
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.ContentType.Should().Contain("application/json");
        ctx.Response.Body.Position = 0;
        using var sr = new StreamReader(ctx.Response.Body);
        var body = await sr.ReadToEndAsync();
        body.Should().Contain("El recurso solicitado no fue encontrado");
    }

    [Fact]
    public async Task Maps_InvalidOperation_to_409()
    {
        RequestDelegate next = _ => throw new InvalidOperationException("conflict");
        var env = Mock.Of<IWebHostEnvironment>();
        var middleware = new ExceptionMiddleware(next, env);
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Maps_KeyNotFound_to_404()
    {
        RequestDelegate next = _ => throw new KeyNotFoundException("missing");
        var env = Mock.Of<IWebHostEnvironment>();
        var middleware = new ExceptionMiddleware(next, env);
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Maps_BadRequestAppException_to_400()
    {
        RequestDelegate next = _ => throw new BadRequestAppException("bad request");
        var env = Mock.Of<IWebHostEnvironment>();
        var middleware = new ExceptionMiddleware(next, env);
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Maps_ArgumentException_to_400()
    {
        RequestDelegate next = _ => throw new ArgumentException("bad arg");
        var env = Mock.Of<IWebHostEnvironment>();
        var middleware = new ExceptionMiddleware(next, env);
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Maps_UnauthorizedAppException_to_401()
    {
        RequestDelegate next = _ => throw new UnauthorizedAppException("nope");
        var env = Mock.Of<IWebHostEnvironment>();
        var middleware = new ExceptionMiddleware(next, env);
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Maps_unknown_exception_to_500()
    {
        RequestDelegate next = _ => throw new FormatException("bad");
        var env = Mock.Of<IWebHostEnvironment>();
        var middleware = new ExceptionMiddleware(next, env);
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
    }
}
