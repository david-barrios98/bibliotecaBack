using Domain.Entities;

namespace Application.Abstractions.Persons;

public interface IPersonRepository
{
    Task AddAsync(PersonEntity person, CancellationToken ct);

    Task<PersonEntity?> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>True si el correo ya está asignado a otra persona activa (creación).</summary>
    Task<bool> IsEmailTakenAsync(string normalizedEmail, CancellationToken ct);

    /// <summary>True si otro registro activo distinto de <paramref name="excludePersonId"/> usa ese correo.</summary>
    Task<bool> IsEmailTakenByAnotherPersonAsync(string normalizedEmail, int excludePersonId, CancellationToken ct);

    /// <summary>Préstamo activo: registro activo y sin fecha de devolución.</summary>
    Task<bool> HasActiveLoansAsync(int personId, CancellationToken ct);

    Task UpdateAsync(PersonEntity person, CancellationToken ct);

    Task ApplySoftDeleteAsync(PersonEntity person, CancellationToken ct);
}
