using Application.Common.Responses;
using Application.DTOs.Persons;

namespace Application.Abstractions.Persons;

public interface IPersonQueries
{
    Task<PagedResult<PersonResponseDto>> GetPersonsAsync(PaginationRequest pagination, string? searchTerm, CancellationToken ct);
    Task<PersonResponseDto?> GetPersonByIdAsync(int id, CancellationToken ct);
}

