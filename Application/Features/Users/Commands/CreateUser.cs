using Application.Abstractions;
using Application.Abstractions.Auth;
using Application.Common.Exceptions;
using Application.DTOs.Users;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Features.Users.Commands;

public sealed record CreateUserCommand(CreateUserRequestDto Request) : IRequest<UserResponseDto>;

public sealed class CreateUserHandler(
    IUserRepository users,
    IUnitOfWork uow) : IRequestHandler<CreateUserCommand, UserResponseDto>
{
    public async Task<UserResponseDto> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var exists = await users.UsernameExistsAsync(request.Request.Username, excludeUserId: null, ct);
        if (exists)
            throw new ConflictAppException("Ya existe un usuario con ese username.");

        var entity = new UserEntity
        {
            Username = request.Request.Username,
            Role = request.Request.Role,
            IsActive = true,
            CreateDate = DateTime.UtcNow,
        };

        var hasher = new PasswordHasher<UserEntity>();
        entity.PasswordHash = hasher.HashPassword(entity, request.Request.Password);

        await uow.BeginAsync(ct);
        try
        {
            await users.AddAsync(entity, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        return new UserResponseDto(
            entity.Id,
            entity.Username,
            entity.Role,
            entity.IsActive,
            entity.CreateDate,
            entity.UpdateDate,
            entity.DeleteDate);
    }
}

