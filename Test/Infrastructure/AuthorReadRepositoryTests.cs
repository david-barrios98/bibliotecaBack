using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistences;
using Infrastructure.Repositories.Authors;
using Microsoft.EntityFrameworkCore;

namespace Test.Infrastructure;

public class AuthorReadRepositoryTests
{
    [Fact]
    public async Task Exists_returns_expected()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var ctx = new AppDbContext(options);

        ctx.CountryEntities.Add(new CountryEntity { Id = 1, Code = "CO", Name = "CO", IsActive = true, CreateDate = DateTime.UtcNow });
        await ctx.SaveChangesAsync();

        ctx.AuthorEntities.Add(new AuthorEntity
        {
            Name = "A",
            LastName = "B",
            BirthDate = DateTime.UtcNow.AddYears(-20),
            CountryId = 1,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        });
        await ctx.SaveChangesAsync();

        var repo = new AuthorReadRepository(ctx);

        (await repo.ExistsAsync(1, CancellationToken.None)).Should().BeTrue();
        (await repo.ExistsAsync(999, CancellationToken.None)).Should().BeFalse();
    }
}
