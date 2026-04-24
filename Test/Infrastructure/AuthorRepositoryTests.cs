using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistences;
using Infrastructure.Repositories.Authors;
using Microsoft.EntityFrameworkCore;

namespace Test.Infrastructure;

public class AuthorRepositoryTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task Add_Get_Update_GetWithBooks_Exists()
    {
        await using var ctx = CreateContext();
        var repo = new AuthorRepository(ctx);

        ctx.CountryEntities.Add(new CountryEntity { Id = 1, Code = "CO", Name = "CO", IsActive = true, CreateDate = DateTime.UtcNow });
        await ctx.SaveChangesAsync();

        var author = new AuthorEntity
        {
            Name = "N",
            LastName = "L",
            BirthDate = DateTime.UtcNow.AddYears(-25),
            CountryId = 1,
            Biography = "b",
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        await repo.AddAuthorAsync(author, CancellationToken.None);
        await ctx.SaveChangesAsync();

        var byId = await repo.GetByIdAsync(author.Id, CancellationToken.None);
        byId.Should().NotBeNull();

        var withBooks = await repo.GetAuthorWithBooksAsync(author.Id, CancellationToken.None);
        withBooks.Should().NotBeNull();
        withBooks!.Books.Should().BeEmpty();

        author.Name = "N2";
        await repo.UpdateAuthorAsync(author, CancellationToken.None);
        await ctx.SaveChangesAsync();

        (await repo.GetByIdAsync(author.Id, CancellationToken.None))!.Name.Should().Be("N2");
    }
}
