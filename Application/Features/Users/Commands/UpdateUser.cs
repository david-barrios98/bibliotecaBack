using Application.Abstractions;
using Application.Abstractions.Auth;
using Application.Common.Exceptions;
using Application.DTOs.Users;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Features.Users.Commands;

public sealed record UpdateUserCommand(int Id, UpdateUserRequestDto Request) : IRequest;

public sealed class UpdateUserHandler(
    IUserRepository users,
    IUnitOfWork uow) : IRequestHandler<UpdateUserCommand>
{
    public async Task Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var entity = await users.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundAppException("Usuario no encontrado.");

        if (!string.IsNullOrWhiteSpace(request.Request.Username) &&
            !string.Equals(request.Request.Username, entity.Username, StringComparison.Ordinal))
        {
            var exists = await users.UsernameExistsAsync(request.Request.Username, excludeUserId: entity.Id, ct);
            if (exists)
                throw new ConflictAppException("Ya existe un usuario con ese username.");
            entity.Username = request.Request.Username;
        }

        if (!string.IsNullOrWhiteSpace(request.Request.Role))
            entity.Role = request.Request.Role;

        if (request.Request.IsActive.HasValue)
        {
            entity.IsActive = request.Request.IsActive.Value;
            entity.DeleteDate = entity.IsActive ? null : DateTime.UtcNow;
        }

        if (!string.IsNullOrWhiteSpace(request.Request.Password))
        {
            var hasher = new PasswordHasher<UserEntity>();
            entity.PasswordHash = hasher.HashPassword(entity, request.Request.Password);
        }

        entity.UpdateDate = DateTime.UtcNow;

        await uow.BeginAsync(ct);
        try
        {
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }
}

