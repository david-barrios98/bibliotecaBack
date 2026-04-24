using Application.Abstractions;
using Application.Abstractions.Books;
using Application.Abstractions.Lookups;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using System;

namespace Application.Features.Books.Commands;

public sealed class UpdateBookHandler(
    IBookRepository repo,
    ILookupRepository lookups,
    IUnitOfWork uow,
    IFileService fileService,
    IWebHostEnvironment env) : IRequestHandler<UpdateBookCommand>
{
    public async Task Handle(UpdateBookCommand request, CancellationToken ct)
    {
        // 1. Verificar existencia del libro
        var book = await repo.GetByIdAsync(request.Id, ct);
        if (book == null)
            throw new NotFoundAppException($"El libro con ID {request.Id} no existe.");

        // 2. Gestionar la imagen si se envió una nueva
        if (request.Request.CoverImage != null)
        {
            // Borrar la imagen anterior del disco si existe
            if (!string.IsNullOrEmpty(env.WebRootPath) &&
                !string.IsNullOrEmpty(book.CoverImagePath))
            {
                var oldFilePath = Path.Combine(env.WebRootPath, book.CoverImagePath);
                if (File.Exists(oldFilePath)) File.Delete(oldFilePath);
            }

            // Subir la nueva imagen
            book.CoverImagePath = await fileService.UploadFileAsync(request.Request.CoverImage, "uploads/books");
        }

        var gender = await lookups.GetGenderByIdAsync(request.Request.GenderId, ct);
        if (gender is null)
            throw new NotFoundAppException("Género no encontrado o inactivo.");

        // 3. Actualizar los campos restantes
        book.Title = request.Request.Title;
        book.GenderId = gender.Id;
        book.NumberOfPages = request.Request.NumberOfPages;
        book.PublishedDate = request.Request.PublishedDate;
        book.AuthorId = request.Request.AuthorId;
        book.UpdateDate = DateTime.UtcNow;

        // 4. Persistencia con Unit of Work
        await uow.BeginAsync(ct);
        try
        {
            await repo.UpdateBookAsync(book, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }
}
