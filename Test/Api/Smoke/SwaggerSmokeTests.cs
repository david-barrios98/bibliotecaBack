using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Test.Api.Smoke;

public class SwaggerSmokeTests
{
    [Fact]
    public async Task Swagger_should_return_200()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:Default",
                    "Server=(localdb)\\MSSQLLocalDB;Database=technicaltest;Trusted_Connection=True;TrustServerCertificate=True;");
            });

        using var client = factory.CreateClient();

        var resp = await client.GetAsync("/swagger/index.html");

        resp.IsSuccessStatusCode.Should().BeTrue();
    }
}

