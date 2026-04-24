using FluentAssertions;
using Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Infrastructure;

public class DependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_throws_when_connection_string_missing()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder().AddInMemoryCollection([]).Build();

        Action act = () => services.AddInfrastructure(config);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*ConnectionStrings:Default*");
    }

    [Fact]
    public void AddInfrastructure_registers_when_connection_string_present()
    {
        var services = new ServiceCollection();
        var dict = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = "Server=(localdb)\\MSSQLLocalDB;Database=testdb;Trusted_Connection=True;TrustServerCertificate=True;"
        };
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict!).Build();

        services.AddInfrastructure(config);

        services.Should().NotBeEmpty();
    }
}
