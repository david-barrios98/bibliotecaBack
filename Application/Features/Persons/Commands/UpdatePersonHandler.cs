using Application.Abstractions;
using Application.Abstractions.Persons;
using Application.Common.Exceptions;
using Application.DTOs.Persons;
using MediatR;

namespace Application.Features.Persons.Commands;

public sealed class UpdatePersonHandler(IPersonRepository repo, IUnitOfWork uow)
    : IRequestHandler<UpdatePersonCommand, PersonResponseDto>
{
    public async Task<PersonResponseDto> Handle(UpdatePersonCommand request, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundAppException("Persona no encontrada o inactiva.");

        var email = string.IsNullOrWhiteSpace(request.Request.Email)
            ? null
            : request.Request.Email.Trim();

        if (email is not null &&
            await repo.IsEmailTakenByAnotherPersonAsync(email, entity.Id, ct))
            throw new ConflictAppException("Ya existe otra persona con ese correo electrónico.");

        entity.FirstName = request.Request.FirstName.Trim();
        entity.LastName = request.Request.LastName.Trim();
        entity.Address = string.IsNullOrWhiteSpace(request.Request.Address)
            ? null
            : request.Request.Address.Trim();
        entity.Email = email;
        entity.Phone = string.IsNullOrWhiteSpace(request.Request.Phone)
            ? null
            : request.Request.Phone.Trim();
        entity.UpdateDate = DateTime.UtcNow;

        await uow.BeginAsync(ct);
        try
        {
            await repo.UpdateAsync(entity, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        return new PersonResponseDto(entity.Id, entity.FirstName, entity.LastName, entity.Address, entity.Email,
            entity.Phone);
    }
}
