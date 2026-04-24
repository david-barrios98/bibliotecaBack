using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Abstractions.Auth;
using Application.Abstractions.Books;
using Application.Abstractions.Lookups;
using Application.Abstractions.Loans;
using Application.Abstractions.Persons;
using Application.Abstractions.Reports;
using Application.Common.Interfaces;
using Infrastructure.Persistences;
using Infrastructure.Queries.Authors;
using Infrastructure.Queries.Books;
using Infrastructure.Queries.Loans;
using Infrastructure.Queries.Persons;
using Infrastructure.Queries.Reports;
using Infrastructure.Repositories.Authors;
using Infrastructure.Repositories.Auth;
using Infrastructure.Repositories.Books;
using Infrastructure.Repositories.Lookups;
using Infrastructure.Repositories.Loans;
using Infrastructure.Repositories.Persons;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Missing connection string 'ConnectionStrings:Default'. Configure it via environment variables (CONNECTIONSTRINGS__DEFAULT) or user secrets.");

        services.AddDbContext<AppDbContext>(opt =>
            opt.UseSqlServer(connectionString));

        services.AddScoped<UnitOfWork>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());

        services.AddScoped<IAuthorQueries, AuthorQueries>();
        services.AddScoped<IAuthorRepository, AuthorRepository>();
        services.AddScoped<IAuthorReadRepository, AuthorReadRepository>();
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IBookQueries, BookQueries>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<ILoanQueries, LoanQueries>();
        services.AddScoped<IPersonQueries, PersonQueries>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<ILookupRepository, LookupRepository>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<IReportQueries, ReportQueries>();
        services.AddScoped<IUserRepository, UserRepository>();

        return services;
    }
}
