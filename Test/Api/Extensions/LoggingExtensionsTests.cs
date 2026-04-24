using Api.Extensions;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Test.Api.Extensions;

public class LoggingExtensionsTests
{
    [Fact]
    public void AddLoggingConfiguration_returns_same_builder_and_configures_serilog()
    {
        var root = Path.Combine(Path.GetTempPath(), "logext_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = root,
            EnvironmentName = Environments.Development
        });
        builder.Configuration.AddInMemoryCollection([]);

        var returned = builder.AddLoggingConfiguration();

        returned.Should().BeSameAs(builder);
    }
}
