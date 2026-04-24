using Application.Abstractions.Books;
using Application.Common.Exceptions;
using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;
using System;

namespace Infrastructure.Repositories.Books;

public class BookRepository(AppDbContext context) : IBookRepository
{
    public async Task<BookEntity?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await context.BooksEntities  
            .Include(b => b.Author)
            .FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task AddBookAsync(BookEntity book, CancellationToken ct)
    {
        await context.BooksEntities.AddAsync(book, ct);

        // Garantía mínima del modelo: si no se especifican copias, creamos 1 por defecto.
        // Esto soporta la regla de inventario sin obligar a cambiar contratos existentes.
        if (book.Copies is null || book.Copies.Count == 0)
        {
            book.Copies = new List<BookCopyEntity>
            {
                new()
                {
                    CopyNumber = 1,
                    CopyCode = "BC-0001",
                    IsActive = true,
                    CreateDate = DateTime.UtcNow
                }
            };
        }
    }

    public async Task UpdateBookAsync(BookEntity book, CancellationToken ct)
    {
        context.BooksEntities.Update(book);
        await Task.CompletedTask; // EF Core marca la entidad como Modified automáticamente
    }

    public async Task DeleteAsync(BookEntity book, CancellationToken ct)
    {
        context.BooksEntities.Remove(book);
        await Task.CompletedTask;
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken ct)
    {
        return await context.BooksEntities.AnyAsync(x => x.Id == id, ct);
    }

    public async Task<BookCopyEntity> AddBookCopyAsync(int bookId, string copyCode, CancellationToken ct)
    {
        var bookExists = await context.BooksEntities.AnyAsync(b => b.Id == bookId && b.IsActive, ct);
        if (!bookExists)
            throw new NotFoundAppException("Libro no encontrado.");

        var normalizedCode = copyCode.Trim();
        if (string.IsNullOrEmpty(normalizedCode))
            throw new BadRequestAppException("CopyCode es obligatorio.");

        var dup = await context.BookCopyEntities.AnyAsync(
            c => c.BookId == bookId && c.IsActive && c.CopyCode == normalizedCode,
            ct);
        if (dup)
            throw new ConflictAppException("Ya existe un ejemplar con ese código para este libro.");

        var maxNum = await context.BookCopyEntities
            .Where(c => c.BookId == bookId && c.IsActive)
            .MaxAsync(c => (int?)c.CopyNumber, ct) ?? 0;

        var entity = new BookCopyEntity
        {
            BookId = bookId,
            CopyNumber = maxNum + 1,
            CopyCode = normalizedCode,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        await context.BookCopyEntities.AddAsync(entity, ct);
        return entity;
    }

    public async Task<BookCopyEntity> UpdateBookCopyAsync(int bookId, int copyId, string copyCode, CancellationToken ct)
    {
        var entity = await context.BookCopyEntities
            .FirstOrDefaultAsync(c => c.Id == copyId && c.BookId == bookId && c.IsActive, ct);

        if (entity is null)
            throw new NotFoundAppException("Ejemplar no encontrado.");

        var normalizedCode = copyCode.Trim();
        if (string.IsNullOrEmpty(normalizedCode))
            throw new BadRequestAppException("CopyCode es obligatorio.");

        var dup = await context.BookCopyEntities.AnyAsync(
            c => c.BookId == bookId && c.Id != copyId && c.IsActive && c.CopyCode == normalizedCode,
            ct);
        if (dup)
            throw new ConflictAppException("Ya existe otro ejemplar con ese código para este libro.");

        entity.CopyCode = normalizedCode;
        entity.UpdateDate = DateTime.UtcNow;
        return entity;
    }

    public async Task DeleteBookCopyAsync(int bookId, int copyId, CancellationToken ct)
    {
        var entity = await context.BookCopyEntities
            .FirstOrDefaultAsync(c => c.Id == copyId && c.BookId == bookId && c.IsActive, ct);

        if (entity is null)
            throw new NotFoundAppException("Ejemplar no encontrado.");

        var activeCopiesCount = await context.BookCopyEntities
            .CountAsync(c => c.BookId == bookId && c.IsActive, ct);
        if (activeCopiesCount <= 1)
            throw new ConflictAppException("No se puede eliminar el único ejemplar activo del libro.");

        var hasActiveLoan = await context.LoanEntities.AnyAsync(
            l => l.BookCopyId == copyId && l.IsActive && l.ReturnDate == null,
            ct);
        if (hasActiveLoan)
            throw new ConflictAppException("No se puede eliminar un ejemplar con préstamo activo.");

        entity.IsActive = false;
        entity.DeleteDate = DateTime.UtcNow;
        entity.UpdateDate = DateTime.UtcNow;
    }
}

