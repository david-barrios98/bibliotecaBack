using Application.Common.Responses;
using Application.DTOs.Users;
using MediatR;

namespace Application.Features.Users.Queries;

public sealed record GetUsersQuery(PaginationRequest Pagination, string? Search)
    : IRequest<PagedResult<UserResponseDto>>;

