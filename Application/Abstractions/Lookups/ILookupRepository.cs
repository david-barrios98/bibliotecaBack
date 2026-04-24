namespace Application.Abstractions.Lookups;

public interface ILookupRepository
{
    /// <summary>
    /// Lista países activos (lookup) para consumo de frontend (combos).
    /// </summary>
    Task<IReadOnlyList<Domain.Entities.CountryEntity>> GetCountriesAsync(CancellationToken ct);

    /// <summary>
    /// Obtiene un país activo por Id (lookup).
    /// </summary>
    Task<Domain.Entities.CountryEntity?> GetCountryByIdAsync(int id, CancellationToken ct);

    /// <summary>
    /// Lista géneros activos (lookup) para consumo de frontend (combos).
    /// </summary>
    Task<IReadOnlyList<Domain.Entities.GenderEntity>> GetGendersAsync(CancellationToken ct);

    /// <summary>
    /// Obtiene un género activo por Id (lookup).
    /// </summary>
    Task<Domain.Entities.GenderEntity?> GetGenderByIdAsync(int id, CancellationToken ct);

    /// <summary>
    /// Obtiene o crea un país (lookup) y devuelve su Id.
    /// </summary>
    Task<int> GetOrCreateCountryIdAsync(string codeOrName, CancellationToken ct);

    /// <summary>
    /// Obtiene o crea un género (lookup) y devuelve su Id.
    /// </summary>
    Task<int> GetOrCreateGenderIdAsync(string name, CancellationToken ct);
}

