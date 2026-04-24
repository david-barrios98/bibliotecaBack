using Application.Abstractions.Books;
using Application.Common.Interfaces;
using Application.Common.Responses;
using Application.DTOs.Books;
using MediatR;

namespace Application.Features.Books.Queries;

/// <summary>
/// Lista libros desde BD y construye URLs de portada sin tocar disco (archivos ausentes no bloquean el listado).
/// </summary>
public sealed class GetBooksHandler(IBookQueries bookQueries, IFileService fileService)
    : IRequestHandler<GetBooksQuery, PagedResult<BookResponseDto>>
{
    public async Task<PagedResult<BookResponseDto>> Handle(GetBooksQuery request, CancellationToken ct)
    {
        var paged = await bookQueries.GetBooksAsync(
            request.Pagination,
            request.AuthorId,
            request.SearchTerm,
            ct);

        var items = paged.Items
            .Select(d =>
            {
                var rel = string.IsNullOrWhiteSpace(d.CoverUrl) ? null : d.CoverUrl.Trim();
                return d with { CoverUrl = fileService.GetFullUrl(rel) };
            })
            .ToList();

        return new PagedResult<BookResponseDto>
        {
            Items = items,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalRecords = paged.TotalRecords
        };
    }
}
