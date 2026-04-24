using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Extensions;

public static class SeedExtensions
{
    public static async Task SeedDevDataAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            return;

        var enabled = app.Configuration.GetValue("Seed:Enabled", false);
        if (!enabled) return;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Asegura que el reviewer solo ejecute "dotnet run" y ya.
        await db.Database.MigrateAsync();

        var username = app.Configuration.GetValue<string>("Seed:Admin:Username") ?? "admin";
        var password = app.Configuration.GetValue<string>("Seed:Admin:Password") ?? "Admin123!";
        var role = app.Configuration.GetValue<string>("Seed:Admin:Role") ?? "Admin";

        var admin = await db.UserEntities.FirstOrDefaultAsync(x => x.Username == username);
        if (admin is null)
        {
            admin = new UserEntity
            {
                Username = username,
                Role = role,
                IsActive = true,
                CreateDate = DateTime.UtcNow
            };
            var hasher = new PasswordHasher<UserEntity>();
            admin.PasswordHash = hasher.HashPassword(admin, password);
            db.UserEntities.Add(admin);
            await db.SaveChangesAsync();
        }

        // Datos demo mínimos para que Swagger tenga contenido.
        // Se mantiene separado del seed de Admin para evitar "autores fantasma" en ambientes reales.
        var demoDataEnabled = app.Configuration.GetValue("Seed:DemoData", false);
        if (!demoDataEnabled) return;

        if (!await db.AuthorEntities.AnyAsync())
        {
            var co = new CountryEntity { Code = "CO", Name = "Colombia", IsActive = true, CreateDate = DateTime.UtcNow };
            var us = new CountryEntity { Code = "US", Name = "United States", IsActive = true, CreateDate = DateTime.UtcNow };
            db.CountryEntities.AddRange(co, us);

            var tech = new GenderEntity { Name = "Técnico", IsActive = true, CreateDate = DateTime.UtcNow };
            db.GenderEntities.Add(tech);
            await db.SaveChangesAsync();

            var a1 = new AuthorEntity
            {
                Name = "Ada",
                LastName = "Lovelace",
                Email = "ada@example.com",
                BirthDate = new DateTime(1815, 12, 10, 0, 0, 0, DateTimeKind.Utc),
                CountryId = us.Id,
                Biography = "Seed demo",
                IsActive = true,
                CreateDate = DateTime.UtcNow
            };
            db.AuthorEntities.Add(a1);
            await db.SaveChangesAsync();

            var b1 = new BookEntity
            {
                Title = "Arquitectura Limpia",
                NumberOfPages = 350,
                PublishedDate = DateTime.UtcNow.AddYears(-1),
                CoverImagePath = null,
                AuthorId = a1.Id,
                GenderId = tech.Id,
                IsActive = true,
                CreateDate = DateTime.UtcNow
            };
            db.BooksEntities.Add(b1);
            await db.SaveChangesAsync();

            // Asegura al menos 1 copia
            if (!await db.BookCopyEntities.AnyAsync(x => x.BookId == b1.Id))
            {
                db.BookCopyEntities.Add(new BookCopyEntity
                {
                    BookId = b1.Id,
                    CopyNumber = 1,
                    CopyCode = "BC-0001",
                    IsActive = true,
                    CreateDate = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }
        }
    }
}

