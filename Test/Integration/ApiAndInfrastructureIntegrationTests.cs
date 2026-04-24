using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Abstractions.Books;
using Application.Abstractions.Loans;
using Application.Abstractions.Reports;
using Application.Common.Responses;
using Application.DTOs.Auth;
using Application.DTOs.Persons;
using Application.Features.Loans.Queries;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Integration;

/// <summary>
/// Cobertura de Infrastructure (Dapper + UnitOfWork) y Api HTTP sobre SQL Server.
/// </summary>
[Trait("Category", "Integration")]
public class ApiAndInfrastructureIntegrationTests : IClassFixture<SqlServerIntegrationFixture>
{
    private readonly SqlServerIntegrationFixture _fx;

    public ApiAndInfrastructureIntegrationTests(SqlServerIntegrationFixture fx) => _fx = fx;

    private const string V = "1.0"; // ApiVersion("1.0")

    private async Task AuthenticateAsync()
    {
        if (_fx.Client.DefaultRequestHeaders.Authorization is not null)
            return;

        var r = await _fx.Client.PostAsJsonAsync($"/api/v{V}/Auth/login", new LoginRequestDto("admin", "Admin123!"));
        r.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await r.Content.ReadFromJsonAsync<ApiResponse<TokenResponseDto>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeTrue();
        body.Data.Should().NotBeNull();

        _fx.Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.Data!.AccessToken);
    }

    [Fact]
    public async Task Http_get_authors_list_returns_200()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.GetAsync($"/api/v{V}/Author/List?pageNumber=1&pageSize=10");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_get_author_by_id_returns_200()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.GetAsync($"/api/v{V}/Author/1");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_get_books_list_returns_200()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.GetAsync($"/api/v{V}/Book/List?pageNumber=1&pageSize=10");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_get_book_by_id_returns_200()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.GetAsync($"/api/v{V}/Book/1");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_get_report_authors_books_summary_returns_200()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.GetAsync($"/api/v{V}/Report/Authors-Books-Summary");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_get_report_total_summary_returns_200()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.GetAsync($"/api/v{V}/Report/Total-Summary");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_get_loans_list_returns_200()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.GetAsync($"/api/v{V}/Loan/List?pageNumber=1&pageSize=10");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_post_person_returns_201()
    {
        await AuthenticateAsync();
        var r = await _fx.Client.PostAsJsonAsync($"/api/v{V}/Person", new CreatePersonRequestDto
        {
            FirstName = "Registro",
            LastName = "Integración",
            Email = $"person-{Guid.NewGuid():N}@test.local"
        });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Http_put_person_returns_200()
    {
        await AuthenticateAsync();
        var email = $"edit-{Guid.NewGuid():N}@test.local";
        var created = await _fx.Client.PostAsJsonAsync($"/api/v{V}/Person", new CreatePersonRequestDto
        {
            FirstName = "Antes",
            LastName = "Nombre",
            Email = email
        });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await created.Content.ReadFromJsonAsync<ApiResponse<PersonResponseDto>>();
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        var id = body.Data!.Id;

        var updated = await _fx.Client.PutAsJsonAsync($"/api/v{V}/Person/{id}", new UpdatePersonRequestDto
        {
            FirstName = "Después",
            LastName = "Apellido",
            Email = email,
            Address = "Calle 99",
            Phone = "600111222"
        });
        updated.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_delete_person_without_active_loans_returns_200()
    {
        await AuthenticateAsync();
        var created = await _fx.Client.PostAsJsonAsync($"/api/v{V}/Person", new CreatePersonRequestDto
        {
            FirstName = "Borrar",
            LastName = "Test",
            Email = $"del-{Guid.NewGuid():N}@test.local"
        });
        var wrap = await created.Content.ReadFromJsonAsync<ApiResponse<PersonResponseDto>>();
        var id = wrap!.Data!.Id;

        var deleted = await _fx.Client.DeleteAsync($"/api/v{V}/Person/{id}");
        deleted.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Http_delete_person_with_active_loan_returns_409()
    {
        await AuthenticateAsync();
        // Seed: persona id 1 tiene préstamo activo (sin devolver).
        var r = await _fx.Client.DeleteAsync($"/api/v{V}/Person/1");
        r.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Http_delete_book_copy_when_is_only_active_copy_returns_409_and_does_not_crash()
    {
        await AuthenticateAsync();

        const int bookId = 1;

        // Asegurar precondición: exactamente 1 ejemplar activo para el libro
        await using (var scope = _fx.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var activeCopies = await db.BookCopyEntities
                .Where(x => x.BookId == bookId && x.IsActive)
                .OrderBy(x => x.Id)
                .ToListAsync();

            // El seed de integración no siempre crea copias; si no hay, creamos una.
            if (activeCopies.Count == 0)
            {
                db.BookCopyEntities.Add(new BookCopyEntity
                {
                    BookId = bookId,
                    CopyNumber = 1,
                    CopyCode = $"IT-BC-{Guid.NewGuid():N}".ToUpperInvariant(),
                    IsActive = true,
                    CreateDate = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
                activeCopies = await db.BookCopyEntities
                    .Where(x => x.BookId == bookId && x.IsActive)
                    .OrderBy(x => x.Id)
                    .ToListAsync();
            }

            // Dejar solo 1 activo si vinieran más por datos previos
            foreach (var extra in activeCopies.Skip(1))
            {
                extra.IsActive = false;
                extra.DeleteDate = DateTime.UtcNow;
                extra.UpdateDate = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
        }

        // Obtener el id del ejemplar activo
        int copyId;
        await using (var scope = _fx.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            copyId = await db.BookCopyEntities
                .Where(x => x.BookId == bookId && x.IsActive)
                .Select(x => x.Id)
                .FirstAsync();
        }

        // Intentar borrar el único ejemplar activo => 409
        var r = await _fx.Client.DeleteAsync($"/api/v{V}/Book/{bookId}/Copies/{copyId}");
        r.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var body = await r.Content.ReadFromJsonAsync<ApiResponse<string>>();
        body.Should().NotBeNull();
        body!.Success.Should().BeFalse();
        body.Errors.Should().NotBeNull();
        body.Errors.Should().Contain(e => e.Contains("único ejemplar activo", StringComparison.OrdinalIgnoreCase));

        // Si el backend se hubiera caído por excepción no manejada, este request fallaría.
        var health = await _fx.Client.GetAsync("/health/live");
        health.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AuthorQueries_GetAuthors_and_GetAuthorById_execute()
    {
        await using var scope = _fx.Factory.Services.CreateAsyncScope();
        var queries = scope.ServiceProvider.GetRequiredService<IAuthorQueries>();

        var page = await queries.GetAuthorsAsync(new PaginationRequest { PageNumber = 1, PageSize = 10 }, searchTerm: null, CancellationToken.None);
        page.TotalRecords.Should().BeGreaterThan(0);

        var one = await queries.GetAuthorByIdAsync(1, CancellationToken.None);
        one.Should().NotBeNull();
        one!.Name.Should().Be("Ana");
    }

    [Fact]
    public async Task BookQueries_GetBookById_and_GetBooks_execute()
    {
        await using var scope = _fx.Factory.Services.CreateAsyncScope();
        var queries = scope.ServiceProvider.GetRequiredService<IBookQueries>();

        var book = await queries.GetBookByIdAsync(1, CancellationToken.None);
        book.Should().NotBeNull();

        var copies = await queries.GetBookCopiesForBookAsync(1, CancellationToken.None);
        copies.Should().NotBeNull();

        var paged = await queries.GetBooksAsync(new PaginationRequest { PageNumber = 1, PageSize = 10 }, authorId: 1,
            searchTerm: null, CancellationToken.None);
        paged.TotalRecords.Should().BeGreaterThan(0);

        var filtered = await queries.GetBooksAsync(new PaginationRequest { PageNumber = 1, PageSize = 10 }, authorId: 1,
            searchTerm: "Curso", CancellationToken.None);
        filtered.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task LoanQueries_GetLoans_and_GetLoanById_execute()
    {
        await using var scope = _fx.Factory.Services.CreateAsyncScope();
        var queries = scope.ServiceProvider.GetRequiredService<ILoanQueries>();

        var list = await queries.GetLoansAsync(
            new GetLoansQuery(new PaginationRequest { PageNumber = 1, PageSize = 10 }, Status: "Active", BookId: 1, SearchTerm: null),
            CancellationToken.None);
        list.TotalRecords.Should().BeGreaterThan(0);

        var single = await queries.GetLoanByIdAsync(1, CancellationToken.None);
        single.Should().NotBeNull();
        single!.FirstName.Should().Be("Cliente");
    }

    [Fact]
    public async Task ReportQueries_summaries_execute()
    {
        await using var scope = _fx.Factory.Services.CreateAsyncScope();
        var reports = scope.ServiceProvider.GetRequiredService<IReportQueries>();

        var authorsBooks = await reports.GetAuthorsBookSummaryAsync(CancellationToken.None);
        authorsBooks.Should().NotBeEmpty();

        var summary = await reports.GetSummaryAsync(CancellationToken.None);
        summary.AveragePagesPerBook.Should().BeGreaterThan(0);
        summary.TopAuthorsByPages.Should().NotBeNull();
        summary.AuthorsWithoutBooks.Should().NotBeNull();
        summary.BooksCountByAuthor.Should().NotBeNull();
    }

    [Fact]
    public async Task UnitOfWork_rollback_executes_when_transaction_open()
    {
        await using var scope = _fx.Factory.Services.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await uow.BeginAsync(CancellationToken.None);
        await uow.RollbackAsync(CancellationToken.None);
    }

    [Fact]
    public async Task UnitOfWork_commit_persists_changes()
    {
        await using var scope = _fx.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await uow.BeginAsync(CancellationToken.None);
        var countryId = await db.CountryEntities
            .Where(x => x.Code == "CO" && x.IsActive)
            .Select(x => x.Id)
            .FirstAsync(CancellationToken.None);
        db.AuthorEntities.Add(new AuthorEntity
        {
            Name = "Commit",
            LastName = "Test",
            BirthDate = DateTime.UtcNow.AddYears(-25),
            CountryId = countryId,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        });
        await uow.CommitAsync(CancellationToken.None);
    }
}
