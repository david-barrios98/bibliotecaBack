using Api.Extensions;
using Infrastructure.DependencyInjection;

// Antes de CreateBuilder: Static Web Assets falla si no existe wwwroot (p. ej. carpeta borrada del disco).
WebHostDirectoryExtensions.EnsureProjectWwwRootExists();

var builder = WebApplication.CreateBuilder(args);

builder
    .AddLoggingConfiguration();

builder.
    Services.AddHttpContextAccessor();

builder.Services
    .AddPresentation()
    .AddSwaggerDocumentation()
    .AddApplicationServices()
    .AddValidation()
    .AddAuth(builder.Configuration)
    .AddHealthChecksFeature()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.Environment.EnsureWebContentDirectories();

await app.SeedDevDataAsync();

app.UsePresentation();
app.UseStaticFiles();

app.Run();