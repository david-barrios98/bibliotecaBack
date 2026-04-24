using Application.Abstractions;
using Application.Abstractions.Books;
using Application.Abstractions.Lookups;
using Application.Common.Interfaces;
using Application.DTOs.Books;
using Application.Features.Books.Commands;
using Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Test.Application.Books;

public class BookCommandHandlerTests
{
    private static Mock<IFormFile> CreateFormFileMock()
    {
        var m = new Mock<IFormFile>(MockBehavior.Strict);
        m.Setup(f => f.OpenReadStream()).Returns(() => new MemoryStream([1]));
        m.Setup(f => f.Length).Returns(1);
        return m;
    }

    [Fact]
    public async Task CreateBook_without_cover_commits_and_maps_response()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var files = new Mock<IFileService>(MockBehavior.Strict);

        lookups.Setup(x => x.GetGenderByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenderEntity { Id = 1, Name = "Ficción", IsActive = true, CreateDate = DateTime.UtcNow });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(x => x.AddBookAsync(It.IsAny<BookEntity>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        files.Setup(f => f.GetFullUrl(It.IsAny<string?>())).Returns((string? p) => string.IsNullOrEmpty(p) ? "" : $"http://localhost/{p}");

        var handler = new CreateBookHandler(repo.Object, lookups.Object, uow.Object, files.Object);
        var cmd = new CreateBookCommand(new CreateBookRequestDto
        {
            Title = "Libro",
            NumberOfPages = 100,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            GenderId = 1,
            AuthorId = 5,
            CoverImage = null
        });

        var dto = await handler.Handle(cmd, CancellationToken.None);

        dto.Title.Should().Be("Libro");
        dto.AuthorId.Should().Be(5);
        files.Verify(f => f.UploadFileAsync(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateBook_with_cover_uploads_file()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var files = new Mock<IFileService>(MockBehavior.Strict);

        lookups.Setup(x => x.GetGenderByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenderEntity { Id = 1, Name = "Ficción", IsActive = true, CreateDate = DateTime.UtcNow });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(x => x.AddBookAsync(It.IsAny<BookEntity>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        files.Setup(f => f.UploadFileAsync(It.IsAny<IFormFile>(), "uploads/books")).ReturnsAsync("uploads/books/x.jpg");
        files.Setup(f => f.GetFullUrl(It.IsAny<string?>())).Returns("http://localhost/cover.jpg");

        var handler = new CreateBookHandler(repo.Object, lookups.Object, uow.Object, files.Object);
        var cmd = new CreateBookCommand(new CreateBookRequestDto
        {
            Title = "Libro",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            GenderId = 1,
            AuthorId = 1,
            CoverImage = CreateFormFileMock().Object
        });

        await handler.Handle(cmd, CancellationToken.None);

        files.Verify(f => f.UploadFileAsync(It.IsAny<IFormFile>(), "uploads/books"), Times.Once);
    }

    [Fact]
    public async Task CreateBook_rolls_back_when_add_fails()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var files = new Mock<IFileService>(MockBehavior.Strict);

        lookups.Setup(x => x.GetGenderByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenderEntity { Id = 1, Name = "X", IsActive = true, CreateDate = DateTime.UtcNow });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(x => x.AddBookAsync(It.IsAny<BookEntity>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        files.Setup(f => f.GetFullUrl(It.IsAny<string?>())).Returns("");

        var handler = new CreateBookHandler(repo.Object, lookups.Object, uow.Object, files.Object);
        var cmd = new CreateBookCommand(new CreateBookRequestDto
        {
            Title = "Libro",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            GenderId = 1,
            AuthorId = 1,
            CoverImage = null
        });

        Func<Task> act = async () => await handler.Handle(cmd, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateBook_throws_when_missing()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetByIdAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync((BookEntity?)null);

        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);

        var handler = new UpdateBookHandler(repo.Object,
            lookups.Object,
            Mock.Of<IUnitOfWork>(),
            Mock.Of<IFileService>(),
            Mock.Of<IWebHostEnvironment>());

        var act = async () => await handler.Handle(new UpdateBookCommand(9, new UpdateBookRequestDto
        {
            Title = "t",
            NumberOfPages = 1,
            PublishedDate = DateTime.UtcNow,
            GenderId = 1,
            AuthorId = 1,
            CoverImage = null
        }), CancellationToken.None);

        await act.Should().ThrowAsync<global::Application.Common.Exceptions.NotFoundAppException>();
    }

    [Fact]
    public async Task UpdateBook_updates_fields_without_touching_image_when_null()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var files = new Mock<IFileService>(MockBehavior.Strict);
        var env = new Mock<IWebHostEnvironment>();
        var webRoot = Path.Combine(Path.GetTempPath(), "webroot_book_" + Guid.NewGuid());
        Directory.CreateDirectory(webRoot);
        env.Setup(e => e.WebRootPath).Returns(webRoot);

        var existing = new BookEntity
        {
            Id = 3,
            Title = "Old",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow.AddYears(-2),
            GenderId = 1,
            AuthorId = 1,
            CoverImagePath = null
        };

        repo.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        lookups.Setup(x => x.GetGenderByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenderEntity { Id = 2, Name = "SciFi", IsActive = true, CreateDate = DateTime.UtcNow });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.UpdateBookAsync(existing, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new UpdateBookHandler(repo.Object, lookups.Object, uow.Object, files.Object, env.Object);

        await handler.Handle(new UpdateBookCommand(3, new UpdateBookRequestDto
        {
            Title = "New",
            NumberOfPages = 20,
            PublishedDate = DateTime.UtcNow.AddYears(-1),
            GenderId = 2,
            AuthorId = 2,
            CoverImage = null
        }), CancellationToken.None);

        existing.Title.Should().Be("New");
        existing.AuthorId.Should().Be(2);
        existing.GenderId.Should().Be(2);
        files.Verify(f => f.UploadFileAsync(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        try { Directory.Delete(webRoot, true); } catch { /* ignore */ }
    }

    [Fact]
    public async Task UpdateBook_deletes_previous_cover_when_uploading_new_one()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var files = new Mock<IFileService>(MockBehavior.Strict);
        var env = new Mock<IWebHostEnvironment>();
        var webRoot = Path.Combine(Path.GetTempPath(), "webroot_book_" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(webRoot, "uploads"));
        var oldRelative = Path.Combine("uploads", "old.txt");
        var oldFull = Path.Combine(webRoot, oldRelative);
        await File.WriteAllTextAsync(oldFull, "data");
        env.Setup(e => e.WebRootPath).Returns(webRoot);

        var existing = new BookEntity
        {
            Id = 7,
            Title = "Old",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow.AddYears(-2),
            GenderId = 1,
            AuthorId = 1,
            CoverImagePath = oldRelative.Replace('\\', '/')
        };

        repo.Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        lookups.Setup(x => x.GetGenderByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenderEntity { Id = 1, Name = "Old", IsActive = true, CreateDate = DateTime.UtcNow });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.UpdateBookAsync(existing, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        files.Setup(f => f.UploadFileAsync(It.IsAny<IFormFile>(), "uploads/books")).ReturnsAsync("uploads/books/new.txt");

        var handler = new UpdateBookHandler(repo.Object, lookups.Object, uow.Object, files.Object, env.Object);

        await handler.Handle(new UpdateBookCommand(7, new UpdateBookRequestDto
        {
            Title = "Old",
            NumberOfPages = 10,
            PublishedDate = DateTime.UtcNow,
            GenderId = 1,
            AuthorId = 1,
            CoverImage = CreateFormFileMock().Object
        }), CancellationToken.None);

        File.Exists(oldFull).Should().BeFalse();
        try { Directory.Delete(webRoot, true); } catch { /* ignore */ }
    }

    [Fact]
    public async Task DeleteBook_throws_when_missing()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((BookEntity?)null);

        var handler = new DeleteBookHandler(repo.Object, Mock.Of<IUnitOfWork>(), Mock.Of<IWebHostEnvironment>());

        var act = async () => await handler.Handle(new DeleteBookCommand(1), CancellationToken.None);

        await act.Should().ThrowAsync<global::Application.Common.Exceptions.NotFoundAppException>();
    }

    [Fact]
    public async Task DeleteBook_removes_cover_and_deletes_entity()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var env = new Mock<IWebHostEnvironment>();
        var webRoot = Path.Combine(Path.GetTempPath(), "webroot_del_" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(webRoot, "uploads"));
        var rel = Path.Combine("uploads", "c.txt");
        var full = Path.Combine(webRoot, rel);
        await File.WriteAllTextAsync(full, "x");
        env.Setup(e => e.WebRootPath).Returns(webRoot);

        var book = new BookEntity
        {
            Id = 4,
            Title = "T",
            NumberOfPages = 2,
            PublishedDate = DateTime.UtcNow,
            GenderId = 1,
            AuthorId = 1,
            CoverImagePath = rel.Replace('\\', '/')
        };

        repo.Setup(r => r.GetByIdAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.DeleteAsync(book, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new DeleteBookHandler(repo.Object, uow.Object, env.Object);

        await handler.Handle(new DeleteBookCommand(4), CancellationToken.None);

        File.Exists(full).Should().BeFalse();
        try { Directory.Delete(webRoot, true); } catch { /* ignore */ }
    }

    [Fact]
    public async Task DeleteBook_rolls_back_when_delete_throws()
    {
        var repo = new Mock<IBookRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());

        var book = new BookEntity
        {
            Id = 4,
            Title = "T",
            NumberOfPages = 2,
            PublishedDate = DateTime.UtcNow,
            GenderId = 1,
            AuthorId = 1,
            CoverImagePath = null
        };

        repo.Setup(r => r.GetByIdAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(r => r.DeleteAsync(book, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("x"));
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new DeleteBookHandler(repo.Object, uow.Object, env.Object);

        Func<Task> act = async () => await handler.Handle(new DeleteBookCommand(4), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
