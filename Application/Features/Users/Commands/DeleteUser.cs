using Application.Abstractions;
using Application.Abstractions.Auth;
using Application.Common.Exceptions;
using MediatR;

namespace Application.Features.Users.Commands;

public sealed record DeleteUserCommand(int Id) : IRequest;

public sealed class DeleteUserHandler(
    IUserRepository users,
    IUnitOfWork uow) : IRequestHandler<DeleteUserCommand>
{
    public async Task Handle(DeleteUserCommand request, CancellationToken ct)
    {
        var entity = await users.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundAppException("Usuario no encontrado.");

        entity.IsActive = false;
        entity.DeleteDate = DateTime.UtcNow;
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

