using Application.Abstractions.Auth;
using Application.DTOs.Users;
using MediatR;

namespace Application.Features.Users.Queries;

public sealed record GetUserByIdQuery(int Id) : IRequest<UserResponseDto?>;

public sealed class GetUserByIdHandler(IUserRepository users)
    : IRequestHandler<GetUserByIdQuery, UserResponseDto?>
{
    public async Task<UserResponseDto?> Handle(GetUserByIdQuery request, CancellationToken ct)
    {
        var u = await users.GetByIdAsync(request.Id, ct);
        if (u is null) return null;

        return new UserResponseDto(
            u.Id,
            u.Username,
            u.Role,
            u.IsActive,
            u.CreateDate,
            u.UpdateDate,
            u.DeleteDate);
    }
}

