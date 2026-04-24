using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Test.Api.Extensions;

/// <summary>
/// Cubre ramas de <c>UsePresentation</c> (Swagger solo en Development/QA).
/// </summary>
public class SwaggerEnvironmentTests
{
    [Fact]
    public async Task Swagger_json_available_in_development()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Default",
                $"Server=(localdb)\\MSSQLLocalDB;Database=SwaggerDev_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True;");
            b.UseEnvironment("Development");
            b.UseContentRoot(Path.GetTempPath());
        });

        using var client = factory.CreateClient();
        var r = await client.GetAsync("/swagger/v1/swagger.json");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Swagger_json_available_in_QA()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Default",
                $"Server=(localdb)\\MSSQLLocalDB;Database=SwaggerQa_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True;");
            b.UseEnvironment("QA");
            b.UseContentRoot(Path.GetTempPath());
        });

        using var client = factory.CreateClient();
        var r = await client.GetAsync("/swagger/v1/swagger.json");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Swagger_not_exposed_in_production()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Default",
                $"Server=(localdb)\\MSSQLLocalDB;Database=SwaggerProd_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True;");
            b.UseEnvironment("Production");
            b.UseContentRoot(Path.GetTempPath());
        });

        using var client = factory.CreateClient();
        var r = await client.GetAsync("/swagger/v1/swagger.json");
        r.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
