using Application.Abstractions;
using Application.Abstractions.Persons;
using Application.Common.Exceptions;
using MediatR;

namespace Application.Features.Persons.Commands;

public sealed class DeletePersonHandler(IPersonRepository repo, IUnitOfWork uow) : IRequestHandler<DeletePersonCommand>
{
    public async Task Handle(DeletePersonCommand request, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundAppException("Persona no encontrada o inactiva.");

        if (await repo.HasActiveLoansAsync(entity.Id, ct))
            throw new ConflictAppException(
                "No se puede eliminar la persona mientras tenga préstamos activos (sin devolver).");

        await uow.BeginAsync(ct);
        try
        {
            await repo.ApplySoftDeleteAsync(entity, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }
}
