using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistences;
using Infrastructure.Repositories.Books;
using Microsoft.EntityFrameworkCore;

namespace Test.Infrastructure;

public class BookRepositoryTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task AddBook_GetById_Update_Delete_Exists_roundtrip()
    {
        await using var ctx = CreateContext();

        ctx.CountryEntities.Add(new CountryEntity { Id = 1, Code = "CO", Name = "CO", IsActive = true, CreateDate = DateTime.UtcNow });
        ctx.GenderEntities.Add(new GenderEntity { Id = 1, Name = "F", IsActive = true, CreateDate = DateTime.UtcNow });
        await ctx.SaveChangesAsync();

        var author = new AuthorEntity
        {
            Name = "A",
            LastName = "B",
            BirthDate = DateTime.UtcNow.AddYears(-40),
            CountryId = 1,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };
        ctx.AuthorEntities.Add(author);
        await ctx.SaveChangesAsync();

        var repo = new BookRepository(ctx);
        var book = new BookEntity
        {
            Title = "Libro",
            GenderId = 1,
            NumberOfPages = 100,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            AuthorId = author.Id,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        await repo.AddBookAsync(book, CancellationToken.None);
        await ctx.SaveChangesAsync();

        book.Id.Should().BeGreaterThan(0);

        var loaded = await repo.GetByIdAsync(book.Id, CancellationToken.None);
        loaded.Should().NotBeNull();
        loaded!.Title.Should().Be("Libro");

        loaded.Title = "Updated";
        await repo.UpdateBookAsync(loaded, CancellationToken.None);
        await ctx.SaveChangesAsync();

        (await repo.ExistsAsync(book.Id, CancellationToken.None)).Should().BeTrue();

        await repo.DeleteAsync(loaded, CancellationToken.None);
        await ctx.SaveChangesAsync();

        (await repo.ExistsAsync(book.Id, CancellationToken.None)).Should().BeFalse();
    }
}
