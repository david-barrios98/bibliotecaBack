using Application.Abstractions.Books;
using Application.Common.Interfaces;
using Application.DTOs.Books;
using Domain.Entities;
using MediatR;

namespace Application.Features.Books.Queries;

public sealed class GetBookByIdHandler(IBookQueries bookQueries, IFileService fileService)
    : IRequestHandler<GetBookByIdQuery, BookDetailResponseDto?>
{
    public async Task<BookDetailResponseDto?> Handle(GetBookByIdQuery request, CancellationToken ct)
    {
        var book = await bookQueries.GetBookByIdAsync(request.Id, ct);
        if (book is null)
            return null;

        var copies = await bookQueries.GetBookCopiesForBookAsync(request.Id, ct);
        var coverUrl = fileService.GetFullUrl(book.CoverImagePath);
        var authorName = FormatAuthorName(book.Author);

        return new BookDetailResponseDto(
            book.Id,
            book.Title,
            book.Gender?.Name ?? string.Empty,
            book.GenderId,
            book.NumberOfPages,
            book.PublishedDate,
            coverUrl,
            book.AuthorId,
            authorName,
            copies);
    }

    private static string FormatAuthorName(AuthorEntity? author)
    {
        if (author is null)
            return "Autor registrado";
        var full = $"{author.Name} {author.LastName}".Trim();
        return string.IsNullOrEmpty(full) ? "Autor registrado" : full;
    }
}
