using Application.Common.Responses;
using Application.DTOs.Authors;
using Domain.Entities;

namespace Application.Abstractions.Authors;

public interface IAuthorQueries
{
    Task<AuthorEntity?> GetAuthorByIdAsync(int id, CancellationToken ct);
    Task<PagedResult<AuthorResponseDto>> GetAuthorsAsync(PaginationRequest request, string? searchTerm, CancellationToken ct);
}