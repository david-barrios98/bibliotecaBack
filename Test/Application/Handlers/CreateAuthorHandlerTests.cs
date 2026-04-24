using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Abstractions.Lookups;
using Application.DTOs.Authors;
using Application.Features.Authors.Commands;
using FluentAssertions;
using Moq;

namespace Test.Application.Handlers;

public class CreateAuthorHandlerTests
{
    [Fact]
    public async Task Should_begin_and_commit_uow_on_success()
    {
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        lookups.Setup(x => x.GetCountryByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new global::Domain.Entities.CountryEntity
            {
                Id = 1,
                Code = "CO",
                Name = "Colombia",
                IsActive = true,
                CreateDate = DateTime.UtcNow
            });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(x => x.AddAuthorAsync(It.IsAny<global::Domain.Entities.AuthorEntity>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new CreateAuthorHandler(repo.Object, lookups.Object, uow.Object);
        var cmd = new CreateAuthorCommand(new AuthorRequestDto
        {
            Name = "Gabriel",
            LastName = "García",
            BirthDate = new DateTime(1927, 3, 6),
            CountryId = 1,
            Biography = "Test"
        });

        var result = await handler.Handle(cmd, CancellationToken.None);

        result.Name.Should().Be("Gabriel");
        uow.Verify(x => x.BeginAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        repo.Verify(x => x.AddAuthorAsync(It.IsAny<global::Domain.Entities.AuthorEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Should_rollback_uow_when_repo_throws()
    {
        var repo = new Mock<IAuthorRepository>(MockBehavior.Strict);
        var lookups = new Mock<ILookupRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);

        lookups.Setup(x => x.GetCountryByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new global::Domain.Entities.CountryEntity
            {
                Id = 1,
                Code = "CO",
                Name = "Colombia",
                IsActive = true,
                CreateDate = DateTime.UtcNow
            });
        uow.Setup(x => x.BeginAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        repo.Setup(x => x.AddAuthorAsync(It.IsAny<global::Domain.Entities.AuthorEntity>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new CreateAuthorHandler(repo.Object, lookups.Object, uow.Object);
        var cmd = new CreateAuthorCommand(new AuthorRequestDto
        {
            Name = "A",
            LastName = "B",
            BirthDate = new DateTime(1990, 1, 1),
            CountryId = 1,
            Biography = null
        });

        Func<Task> act = async () => await handler.Handle(cmd, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        uow.Verify(x => x.BeginAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

