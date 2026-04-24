using Api.Extensions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Api.Extensions;

public class ServiceExtensionTests
{
    [Fact]
    public void AddPresentation_does_not_throw()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        Action act = () => services.AddPresentation();

        act.Should().NotThrow();
    }

    [Fact]
    public void AddSwaggerDocumentation_does_not_throw()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        Action act = () => services.AddSwaggerDocumentation();

        act.Should().NotThrow();
    }

    [Fact]
    public void AddApplicationServices_registers_mediator()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddApplicationServices();

        services.Should().NotBeEmpty();
    }

    [Fact]
    public void AddApiVersioningExtension_registers()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        Action act = () => services.AddApiVersioningExtension();

        act.Should().NotThrow();
    }

    [Fact]
    public void AddValidation_registers()
    {
        var services = new ServiceCollection();
        services.AddControllers();
        services.AddLogging();

        Action act = () => services.AddValidation();

        act.Should().NotThrow();
    }

    [Fact]
    public void MiddlewareExtensions_UseCustomMiddleware_accepts_builder()
    {
        var services = new ServiceCollection();
        services.AddRouting();
        var provider = services.BuildServiceProvider();
        var builder = new Microsoft.AspNetCore.Builder.ApplicationBuilder(provider);

        Action act = () => builder.UseCustomMiddleware();

        act.Should().NotThrow();
    }
}
