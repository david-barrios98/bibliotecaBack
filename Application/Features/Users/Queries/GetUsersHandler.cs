using Application.Abstractions.Auth;
using Application.Common.Responses;
using Application.DTOs.Users;
using MediatR;

namespace Application.Features.Users.Queries;

public sealed class GetUsersHandler(IUserRepository users)
    : IRequestHandler<GetUsersQuery, PagedResult<UserResponseDto>>
{
    public async Task<PagedResult<UserResponseDto>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        var page = await users.GetPagedAsync(request.Pagination, request.Search, ct);
        return new PagedResult<UserResponseDto>
        {
            Items = page.Items.Select(x => new UserResponseDto(
                x.Id,
                x.Username,
                x.Role,
                x.IsActive,
                x.CreateDate,
                x.UpdateDate,
                x.DeleteDate)),
            TotalRecords = page.TotalRecords,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        };
    }
}

