using Application.Abstractions;
using Application.Abstractions.Persons;
using Application.Common.Exceptions;
using Application.DTOs.Persons;
using Domain.Entities;
using MediatR;

namespace Application.Features.Persons.Commands;

public sealed class CreatePersonHandler(IPersonRepository repo, IUnitOfWork uow)
    : IRequestHandler<CreatePersonCommand, PersonResponseDto>
{
    public async Task<PersonResponseDto> Handle(CreatePersonCommand request, CancellationToken ct)
    {
        var email = string.IsNullOrWhiteSpace(request.Request.Email)
            ? null
            : request.Request.Email.Trim();

        if (email is not null && await repo.IsEmailTakenAsync(email, ct))
            throw new ConflictAppException("Ya existe otra persona con ese correo electrónico.");

        var entity = new PersonEntity
        {
            FirstName = request.Request.FirstName.Trim(),
            LastName = request.Request.LastName.Trim(),
            Address = string.IsNullOrWhiteSpace(request.Request.Address)
                ? null
                : request.Request.Address.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Request.Phone)
                ? null
                : request.Request.Phone.Trim(),
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        await uow.BeginAsync(ct);
        try
        {
            await repo.AddAsync(entity, ct);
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
