using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Abstractions.Lookups;
using Application.DTOs.Authors;
using Application.Features.Authors.Commands;
using Domain.Entities;
using FluentAssertions;
using Moq;

namespace Test.Application.Authors;

public class AuthorCommandHandlerTests
{
    [Fact]
    public async Task UpdateAuthor_throws_when_author_missing()
    {
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync((AuthorEntity?)null);

        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var h = new UpdateAuthorHandler(repo.Object, lookups.Object, Mock.Of<IUnitOfWork>());

        var act = async () => await h.Handle(new UpdateAuthorCommand(5, new AuthorRequestDto
        {
            Name = "a",
            LastName = "b",
            BirthDate = new DateTime(1990, 1, 1),
            CountryId = 1,
            Biography = null
        }), CancellationToken.None);

        await act.Should().ThrowAsync<global::Application.Common.Exceptions.NotFoundAppException>();
    }

    [Fact]
    public async Task UpdateAuthor_throws_when_deleted()
    {
        var author = new AuthorEntity { Id = 1, IsActive = false, Name = "a", LastName = "b", BirthDate = DateTime.UtcNow.AddYears(-20), CountryId = 1 };
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(author);

        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var h = new UpdateAuthorHandler(repo.Object, lookups.Object, Mock.Of<IUnitOfWork>());

        var act = async () => await h.Handle(new UpdateAuthorCommand(1, new AuthorRequestDto
        {
            Name = "a",
            LastName = "b",
            BirthDate = new DateTime(1990, 1, 1),
            CountryId = 1,
            Biography = null
        }), CancellationToken.None);

        await act.Should().ThrowAsync<global::Application.Common.Exceptions.NotFoundAppException>();
    }

    [Fact]
    public async Task UpdateAuthor_commits_on_success()
    {
        var author = new AuthorEntity { Id = 1, IsActive = true, Name = "a", LastName = "b", BirthDate = DateTime.UtcNow.AddYears(-20), CountryId = 1 };
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(author);
        lookups.Setup(x => x.GetCountryByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CountryEntity { Id = 2, Code = "CO", Name = "Colombia", IsActive = true, CreateDate = DateTime.UtcNow });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.UpdateAuthorAsync(author, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var h = new UpdateAuthorHandler(repo.Object, lookups.Object, uow.Object);

        await h.Handle(new UpdateAuthorCommand(1, new AuthorRequestDto
        {
            Name = "N",
            LastName = "L",
            BirthDate = new DateTime(1988, 5, 5),
            CountryId = 2,
            Biography = "bio"
        }), CancellationToken.None);

        author.Name.Should().Be("N");
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAuthor_throws_when_missing()
    {
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetAuthorWithBooksAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync((AuthorEntity?)null);

        var h = new DeleteAuthorHandler(repo.Object, Mock.Of<IUnitOfWork>());

        var act = async () => await h.Handle(new DeleteAuthorCommand(9), CancellationToken.None);

        await act.Should().ThrowAsync<global::Application.Common.Exceptions.NotFoundAppException>();
    }

    [Fact]
    public async Task DeleteAuthor_throws_when_has_books()
    {
        var author = new AuthorEntity
        {
            Id = 2,
            Name = "a",
            LastName = "b",
            BirthDate = DateTime.UtcNow.AddYears(-30),
            CountryId = 1,
            Books = [new BookEntity { Title = "B", AuthorId = 2, GenderId = 1, NumberOfPages = 1, PublishedDate = DateTime.UtcNow }]
        };
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetAuthorWithBooksAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(author);

        var h = new DeleteAuthorHandler(repo.Object, Mock.Of<IUnitOfWork>());

        var act = async () => await h.Handle(new DeleteAuthorCommand(2), CancellationToken.None);

        await act.Should().ThrowAsync<global::Application.Common.Exceptions.ConflictAppException>();
    }

    [Fact]
    public async Task DeleteAuthor_soft_deletes_when_no_books()
    {
        var author = new AuthorEntity
        {
            Id = 2,
            Name = "a",
            LastName = "b",
            BirthDate = DateTime.UtcNow.AddYears(-30),
            CountryId = 1,
            Books = []
        };
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repo.Setup(r => r.GetAuthorWithBooksAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(author);
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.UpdateAuthorAsync(author, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var h = new DeleteAuthorHandler(repo.Object, uow.Object);

        await h.Handle(new DeleteAuthorCommand(2), CancellationToken.None);

        author.IsActive.Should().BeFalse();
        author.DeleteDate.Should().NotBeNull();
    }
}
