using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Abstractions.Books;
using Application.Abstractions.Lookups;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.DTOs.Books;
using Domain.Entities;
using MediatR;
using System;

namespace Application.Features.Books.Commands;

public sealed class CreateBookHandler(IBookRepository repo, ILookupRepository lookups, IUnitOfWork uow, IFileService fileService)
    : IRequestHandler<CreateBookCommand, BookResponseDto>
{
    public async Task<BookResponseDto> Handle(CreateBookCommand request, CancellationToken ct)
    {
        string? imagePath = null;

        if (request.Request.CoverImage != null)
        {
            imagePath = await fileService.UploadFileAsync(request.Request.CoverImage, "uploads/books");
        }

        var gender = await lookups.GetGenderByIdAsync(request.Request.GenderId, ct);
        if (gender is null)
            throw new NotFoundAppException("Género no encontrado o inactivo.");

        var entity = new BookEntity
        {
            Title = request.Request.Title,
            AuthorId = request.Request.AuthorId,
            CoverImagePath = imagePath,
            GenderId = gender.Id,
            PublishedDate = request.Request.PublishedDate,
            NumberOfPages = request.Request.NumberOfPages,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        await uow.BeginAsync(ct);
        try
        {
            await repo.AddBookAsync(entity, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw; 
        }



        return new BookResponseDto(
            entity.Id,
            entity.Title,
            gender.Name,
            fileService.GetFullUrl(entity.CoverImagePath),
            entity.AuthorId,
            entity.Author?.Name + " " + entity.Author?.LastName ?? "Autor registrado",
            CopyNumber: null,
            CopyCode: null

        );
    }
}
