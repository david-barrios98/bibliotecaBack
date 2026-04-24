using Application.Abstractions;
using Application.Abstractions.Books;
using Application.Abstractions.Loans;
using Application.Abstractions.Persons;
using Application.Common.Responses;
using Application.DTOs.Loans;
using Application.Features.Books.Commands;
using Application.Features.Loans.Commands;
using Application.Features.Loans.Queries;
using Domain.Entities;
using FluentAssertions;
using Moq;

namespace Test.Application.Loans;

public class LoanHandlerTests
{
    [Fact]
    public async Task CreateLoan_throws_when_book_missing()
    {
        var loanRepo = new Mock<ILoanRepository>(MockBehavior.Strict);
        var books = new Mock<IBookQueries>(MockBehavior.Strict);
        books.Setup(b => b.GetBookByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((BookEntity?)null);

        var h = new CreateLoanHandler(loanRepo.Object, books.Object, Mock.Of<IPersonRepository>(), Mock.Of<IUnitOfWork>());

        var r = await h.Handle(new CreateLoanCommand(1, 1, DateTime.UtcNow, DateTime.UtcNow.AddDays(7)), CancellationToken.None);
        r.Success.Should().BeFalse();
        r.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task CreateLoan_throws_when_person_missing()
    {
        var loanRepo = new Mock<ILoanRepository>(MockBehavior.Strict);
        var books = new Mock<IBookQueries>(MockBehavior.Strict);
        books.Setup(b => b.GetBookByIdAsync(8, It.IsAny<CancellationToken>())).ReturnsAsync(new BookEntity
        {
            Id = 8,
            Title = "T",
            GenderId = 1,
            Gender = new GenderEntity { Id = 1, Name = "g" },
            NumberOfPages = 1,
            PublishedDate = DateTime.UtcNow,
            AuthorId = 1
        });
        var persons = new Mock<IPersonRepository>(MockBehavior.Strict);
        persons.Setup(p => p.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((PersonEntity?)null);

        var h = new CreateLoanHandler(loanRepo.Object, books.Object, persons.Object, Mock.Of<IUnitOfWork>());

        var r = await h.Handle(new CreateLoanCommand(8, 99, DateTime.UtcNow, DateTime.UtcNow.AddDays(7)), CancellationToken.None);
        r.Success.Should().BeFalse();
        r.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task CreateLoan_throws_when_active_loan_exists()
    {
        var loanRepo = new Mock<ILoanRepository>(MockBehavior.Strict);
        var books = new Mock<IBookQueries>(MockBehavior.Strict);
        books.Setup(b => b.GetBookByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(new BookEntity
        {
            Id = 2,
            Title = "T",
            GenderId = 1,
            Gender = new GenderEntity { Id = 1, Name = "g" },
            NumberOfPages = 1,
            PublishedDate = DateTime.UtcNow,
            AuthorId = 1
        });
        loanRepo.Setup(l => l.GetAvailableCopyIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);

        var persons = new Mock<IPersonRepository>(MockBehavior.Strict);
        persons.Setup(p => p.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PersonEntity { Id = 1, FirstName = "x", LastName = "y", IsActive = true });

        var h = new CreateLoanHandler(loanRepo.Object, books.Object, persons.Object, Mock.Of<IUnitOfWork>());

        var r = await h.Handle(new CreateLoanCommand(2, 1, DateTime.UtcNow, DateTime.UtcNow.AddDays(7)), CancellationToken.None);
        r.Success.Should().BeFalse();
        r.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task CreateLoan_throws_when_loan_after_due()
    {
        var loanRepo = new Mock<ILoanRepository>(MockBehavior.Strict);
        var books = new Mock<IBookQueries>(MockBehavior.Strict);
        books.Setup(b => b.GetBookByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(new BookEntity
        {
            Id = 3,
            Title = "T",
            GenderId = 1,
            Gender = new GenderEntity { Id = 1, Name = "g" },
            NumberOfPages = 1,
            PublishedDate = DateTime.UtcNow,
            AuthorId = 1
        });
        loanRepo.Setup(l => l.GetAvailableCopyIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(10);

        var persons = new Mock<IPersonRepository>(MockBehavior.Strict);
        persons.Setup(p => p.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PersonEntity { Id = 1, FirstName = "x", LastName = "y", IsActive = true });

        var h = new CreateLoanHandler(loanRepo.Object, books.Object, persons.Object, Mock.Of<IUnitOfWork>());

        var due = DateTime.UtcNow;
        var loanDate = due.AddDays(1);

        var r = await h.Handle(new CreateLoanCommand(3, 1, loanDate, due), CancellationToken.None);
        r.Success.Should().BeFalse();
        r.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task CreateLoan_persists_and_returns_dto()
    {
        var loanRepo = new Mock<ILoanRepository>(MockBehavior.Strict);
        var books = new Mock<IBookQueries>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        books.Setup(b => b.GetBookByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new BookEntity
        {
            Id = 5,
            Title = "Titulo",
            GenderId = 1,
            Gender = new GenderEntity { Id = 1, Name = "g" },
            NumberOfPages = 20,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            AuthorId = 9
        });
        loanRepo.Setup(l => l.GetAvailableCopyIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(11);
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        loanRepo.Setup(l => l.AddAsync(It.IsAny<LoanEntity>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask)
            .Callback<LoanEntity, CancellationToken>((loan, _) => loan.Id = 99);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var persons = new Mock<IPersonRepository>(MockBehavior.Strict);
        persons.Setup(p => p.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PersonEntity { Id = 10, FirstName = "Borrower", LastName = "Test", IsActive = true });

        var h = new CreateLoanHandler(loanRepo.Object, books.Object, persons.Object, uow.Object);

        var start = DateTime.UtcNow.Date;
        var due = start.AddDays(14);
        var r = await h.Handle(new CreateLoanCommand(5, 10, start, due), CancellationToken.None);

        r.Success.Should().BeTrue();
        r.Data.Should().NotBeNull();
        r.Data!.BookTitle.Should().Be("Titulo");
        r.Data.Id.Should().Be(99);
        r.Data.Status.Should().Be("Active");
    }

    [Fact]
    public async Task ReturnBook_throws_when_loan_missing()
    {
        var loans = new Mock<ILoanRepository>(MockBehavior.Strict);
        loans.Setup(l => l.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((LoanEntity?)null);

        var h = new ReturnBookHandler(loans.Object, Mock.Of<IUnitOfWork>());

        var r = await h.Handle(new ReturnBookCommand(1), CancellationToken.None);
        r.Success.Should().BeFalse();
        r.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task ReturnBook_throws_when_already_returned()
    {
        var loan = new LoanEntity
        {
            Id = 1,
            BookId = 2,
            PersonId = 1,
            Person = new PersonEntity { FirstName = "x", LastName = "t" },
            LoanDate = DateTime.UtcNow.AddDays(-10),
            DueDate = DateTime.UtcNow,
            ReturnDate = DateTime.UtcNow.AddDays(-1),
            Status = "Returned"
        };
        var loans = new Mock<ILoanRepository>(MockBehavior.Strict);
        loans.Setup(l => l.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(loan);

        var h = new ReturnBookHandler(loans.Object, Mock.Of<IUnitOfWork>());

        var r = await h.Handle(new ReturnBookCommand(1), CancellationToken.None);
        r.Success.Should().BeFalse();
        r.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ReturnBook_commits_when_ok()
    {
        var loan = new LoanEntity
        {
            Id = 3,
            BookId = 2,
            PersonId = 1,
            Person = new PersonEntity { FirstName = "x", LastName = "t" },
            LoanDate = DateTime.UtcNow.AddDays(-10),
            DueDate = DateTime.UtcNow,
            ReturnDate = null,
            Status = "Active"
        };
        var loans = new Mock<ILoanRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        loans.Setup(l => l.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(loan);
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        loans.Setup(l => l.UpdateAsync(loan, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var h = new ReturnBookHandler(loans.Object, uow.Object);

        await h.Handle(new ReturnBookCommand(3), CancellationToken.None);

        loan.ReturnDate.Should().NotBeNull();
        loan.Status.Should().Be("Returned");
    }

    [Fact]
    public async Task GetLoansQuery_delegates()
    {
        var expected = new PagedResult<LoanResponseDto>
        {
            PageNumber = 1,
            PageSize = 10,
            TotalRecords = 0,
            Items = []
        };
        var q = new Mock<ILoanQueries>(MockBehavior.Strict);
        var pagination = new PaginationRequest { PageNumber = 1, PageSize = 10 };
        q.Setup(x => x.GetLoansAsync(It.IsAny<GetLoansQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var h = new GetLoansQueryHandler(q.Object);
        var query = new GetLoansQuery(pagination, "Active", 4, SearchTerm: null);
        var r = await h.Handle(query, CancellationToken.None);

        r.Should().BeSameAs(expected);
    }
}
