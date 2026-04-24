using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistences;
using Infrastructure.Repositories.Loans;
using Microsoft.EntityFrameworkCore;

namespace Test.Infrastructure;

public class LoanRepositoryTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task HasActiveLoan_Add_Get_Update_roundtrip()
    {
        await using var ctx = CreateContext();

        ctx.CountryEntities.Add(new CountryEntity { Id = 1, Code = "CO", Name = "CO", IsActive = true, CreateDate = DateTime.UtcNow });
        ctx.GenderEntities.Add(new GenderEntity { Id = 1, Name = "G", IsActive = true, CreateDate = DateTime.UtcNow });
        await ctx.SaveChangesAsync();

        var author = new AuthorEntity
        {
            Name = "A",
            LastName = "B",
            BirthDate = DateTime.UtcNow.AddYears(-30),
            CountryId = 1,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };
        ctx.AuthorEntities.Add(author);
        await ctx.SaveChangesAsync();

        var book = new BookEntity
        {
            Title = "T",
            GenderId = 1,
            NumberOfPages = 50,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            AuthorId = author.Id,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };
        ctx.BooksEntities.Add(book);
        await ctx.SaveChangesAsync();

        // Al menos 1 copia por libro para prestar
        ctx.BookCopyEntities.Add(new BookCopyEntity
        {
            BookId = book.Id,
            CopyNumber = 1,
            CopyCode = "BC-0001",
            IsActive = true,
            CreateDate = DateTime.UtcNow
        });
        await ctx.SaveChangesAsync();

        var copyId = ctx.BookCopyEntities.Single().Id;

        var repo = new LoanRepository(ctx);

        (await repo.HasActiveLoanAsync(book.Id, CancellationToken.None)).Should().BeFalse();

        var loan = new LoanEntity
        {
            BookId = book.Id,
            BookCopyId = copyId,
            PersonId = 1,
            Person = new PersonEntity { FirstName = "X", LastName = "Test" },
            LoanDate = DateTime.UtcNow.AddDays(-2),
            DueDate = DateTime.UtcNow.AddDays(5),
            Status = "Active",
            ReturnDate = null,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        await repo.AddAsync(loan, CancellationToken.None);
        await ctx.SaveChangesAsync();

        (await repo.HasActiveLoanAsync(book.Id, CancellationToken.None)).Should().BeTrue();

        var loaded = await repo.GetByIdAsync(loan.Id, CancellationToken.None);
        loaded.Should().NotBeNull();

        loaded!.ReturnDate = DateTime.UtcNow;
        await repo.UpdateAsync(loaded, CancellationToken.None);
        await ctx.SaveChangesAsync();

        (await repo.HasActiveLoanAsync(book.Id, CancellationToken.None)).Should().BeFalse();
    }
}
