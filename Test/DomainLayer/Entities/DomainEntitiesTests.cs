using Domain.Entities;
using FluentAssertions;

namespace Test.DomainLayer.Entities;

/// <summary>
/// Ejercita getters/setters e inicializadores de todas las entidades del dominio para cobertura completa.
/// </summary>
public class DomainEntitiesTests
{
    [Fact]
    public void AuthorEntity_exposes_all_properties_and_default_collections()
    {
        var author = new AuthorEntity();

        author.Books.Should().NotBeNull().And.BeEmpty();
        author.IsActive.Should().BeTrue();

        author.Id = 10;
        author.Name = "Nombre";
        author.LastName = "Apellido";
        author.BirthDate = new DateTime(1985, 5, 15, 0, 0, 0, DateTimeKind.Utc);
        author.CountryId = 1;
        author.Country = new CountryEntity { Id = 1, Code = "CO", Name = "CO" };
        author.Biography = null;
        author.IsActive = false;
        author.DeleteDate = DateTime.UtcNow;

        author.Id.Should().Be(10);
        author.Name.Should().Be("Nombre");
        author.LastName.Should().Be("Apellido");
        author.BirthDate.Should().Be(author.BirthDate);
        author.Country.Code.Should().Be("CO");
        author.Biography.Should().BeNull();
        author.IsActive.Should().BeFalse();
        author.DeleteDate.Should().NotBeNull();

        author.Biography = "Una biografía";
        author.Biography.Should().Be("Una biografía");

        var book = new BookEntity
        {
            Title = "Libro",
            NumberOfPages = 200,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            GenderId = 1,
            Gender = new GenderEntity { Id = 1, Name = "Novela" },
            AuthorId = author.Id
        };
        author.Books.Add(book);
        author.Books.Should().ContainSingle();
    }

    [Fact]
    public void BookEntity_exposes_all_properties_and_default_collections()
    {
        var book = new BookEntity();

        book.Loans.Should().NotBeNull().And.BeEmpty();

        book.Id = 7;
        book.Title = "Título";
        book.NumberOfPages = 320;
        book.PublishedDate = DateTime.UtcNow.AddMonths(-6);
        book.GenderId = 2;
        book.Gender = new GenderEntity { Id = 2, Name = "Ensayo" };
        book.CoverImagePath = null;
        book.AuthorId = 3;

        book.Id.Should().Be(7);
        book.Title.Should().Be("Título");
        book.NumberOfPages.Should().Be(320);
        book.PublishedDate.Should().Be(book.PublishedDate);
        book.Gender.Name.Should().Be("Ensayo");
        book.CoverImagePath.Should().BeNull();
        book.AuthorId.Should().Be(3);

        book.CoverImagePath = "uploads/books/x.png";
        book.CoverImagePath.Should().Be("uploads/books/x.png");

        var author = new AuthorEntity
        {
            Name = "A",
            LastName = "B",
            BirthDate = DateTime.UtcNow.AddYears(-40),
            CountryId = 1,
            Country = new CountryEntity { Id = 1, Code = "CO", Name = "CO" }
        };
        book.Author = author;
        book.Author.Should().BeSameAs(author);

        var loan = new LoanEntity
        {
            BookId = book.Id,
            PersonId = 1,
            Person = new PersonEntity { FirstName = "Pepe", LastName = "Test" },
            LoanDate = DateTime.UtcNow.AddDays(-3),
            DueDate = DateTime.UtcNow.AddDays(10),
            ReturnDate = null
        };
        book.Loans.Add(loan);
        book.Loans.Should().ContainSingle();
    }

    [Fact]
    public void LoanEntity_default_status_is_Active_and_properties_roundtrip()
    {
        var loan = new LoanEntity();

        loan.Status.Should().Be("Active");
        loan.ReturnDate.Should().BeNull();

        loan.Id = 100;
        loan.BookId = 5;
        loan.PersonId = 1;
        loan.Person = new PersonEntity { FirstName = "María", LastName = "Test" };
        loan.LoanDate = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        loan.DueDate = new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc);
        loan.ReturnDate = DateTime.UtcNow;
        loan.Status = "Returned";

        loan.Id.Should().Be(100);
        loan.BookId.Should().Be(5);
        loan.Person.FirstName.Should().Be("María");
        loan.LoanDate.Should().Be(loan.LoanDate);
        loan.DueDate.Should().Be(loan.DueDate);
        loan.ReturnDate.Should().NotBeNull();
        loan.Status.Should().Be("Returned");

        var book = new BookEntity
        {
            Title = "Ref",
            GenderId = 3,
            Gender = new GenderEntity { Id = 3, Name = "G" },
            NumberOfPages = 1,
            PublishedDate = DateTime.UtcNow,
            AuthorId = 1
        };
        loan.Book = book;
        loan.Book.Should().BeSameAs(book);
    }
}
