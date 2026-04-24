using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Integration;

/// <summary>
/// Host de integración con SQL Server (por defecto LocalDB). Requiere LocalDB o una cadena en INTEGRATION_TEST_CONNECTION.
/// </summary>
public sealed class SqlServerIntegrationFixture : IAsyncLifetime
{
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "int_api_" + Guid.NewGuid().ToString("N"));
    private readonly string _databaseName = $"BibliotecaCov_{Guid.NewGuid():N}";

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;

    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        ConnectionString = BuildConnectionString(_databaseName);
        Directory.CreateDirectory(_contentRoot);
        Directory.CreateDirectory(Path.Combine(_contentRoot, "wwwroot"));

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", ConnectionString);
            builder.UseSetting("Jwt:Issuer", "biblioteca-api");
            builder.UseSetting("Jwt:Audience", "biblioteca-admin");
            builder.UseSetting("Jwt:SigningKey", "TEST_ONLY_SIGNING_KEY_32_CHARS_MIN_123456");
            builder.UseSetting("Jwt:AccessTokenMinutes", "30");
            builder.UseSetting("Jwt:RefreshTokenDays", "7");
            builder.UseEnvironment("Development");
            builder.UseContentRoot(_contentRoot);
        });

        Client = Factory.CreateClient();

        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (Factory is not null)
            {
                await using var scope = Factory.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.EnsureDeletedAsync();
                await Factory.DisposeAsync();
            }
        }
        finally
        {
            try
            {
                if (Directory.Exists(_contentRoot))
                    Directory.Delete(_contentRoot, true);
            }
            catch
            {
                // ignore
            }
        }
    }

    private static string BuildConnectionString(string databaseName)
    {
        var fromEnv = Environment.GetEnvironmentVariable("INTEGRATION_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(fromEnv))
            return fromEnv.Contains("{Database}", StringComparison.Ordinal)
                ? fromEnv.Replace("{Database}", databaseName, StringComparison.Ordinal)
                : fromEnv;

        return $"Server=(localdb)\\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;";
    }

    private static async Task SeedAsync(AppDbContext db)
    {
        var c1 = new CountryEntity { Code = "CO", Name = "CO", IsActive = true, CreateDate = DateTime.UtcNow };
        var c2 = new CountryEntity { Code = "US", Name = "US", IsActive = true, CreateDate = DateTime.UtcNow };
        db.CountryEntities.AddRange(c1, c2);

        var g1 = new GenderEntity { Name = "Técnico", IsActive = true, CreateDate = DateTime.UtcNow };
        var g2 = new GenderEntity { Name = "Software", IsActive = true, CreateDate = DateTime.UtcNow };
        db.GenderEntities.AddRange(g1, g2);
        await db.SaveChangesAsync();

        var a1 = new AuthorEntity
        {
            Name = "Ana",
            LastName = "García",
            BirthDate = new DateTime(1990, 3, 15, 0, 0, 0, DateTimeKind.Utc),
            CountryId = c1.Id,
            Biography = "Bio",
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };
        var a2 = new AuthorEntity
        {
            Name = "Bob",
            LastName = "SinLibros",
            BirthDate = new DateTime(1988, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CountryId = c2.Id,
            Biography = null,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        db.AuthorEntities.AddRange(a1, a2);
        await db.SaveChangesAsync();

        var b1 = new BookEntity
        {
            Title = "Curso API",
            NumberOfPages = 120,
            PublishedDate = DateTime.UtcNow.AddYears(-2),
            GenderId = g1.Id,
            CoverImagePath = null,
            AuthorId = a1.Id,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };
        var b2 = new BookEntity
        {
            Title = "Patrones",
            NumberOfPages = 340,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            GenderId = g2.Id,
            CoverImagePath = "uploads/x.png",
            AuthorId = a1.Id,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        db.BooksEntities.AddRange(b1, b2);
        await db.SaveChangesAsync();

        // Usuario admin por defecto para pruebas de integración (auth global)
        var admin = new UserEntity
        {
            Username = "admin",
            Role = "Admin",
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };
        var hasher = new PasswordHasher<UserEntity>();
        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");
        db.UserEntities.Add(admin);
        await db.SaveChangesAsync();

        var p1 = new PersonEntity
        {
            FirstName = "Cliente",
            LastName = "Demo",
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };
        db.PersonEntities.Add(p1);
        await db.SaveChangesAsync();

        db.LoanEntities.Add(new LoanEntity
        {
            BookId = b1.Id,
            PersonId = p1.Id,
            LoanDate = DateTime.UtcNow.AddDays(-4),
            DueDate = DateTime.UtcNow.AddDays(10),
            ReturnDate = null,
            Status = "Active",
            IsActive = true,
            CreateDate = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }
}
