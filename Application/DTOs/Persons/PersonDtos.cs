namespace Application.DTOs.Persons;

public sealed record PersonResponseDto(
    int Id,
    string FirstName,
    string LastName,
    string? Address,
    string? Email,
    string? Phone);

/// <summary>Alta de prestatario (persona).</summary>
public sealed class CreatePersonRequestDto
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

/// <summary>Actualización de datos de persona.</summary>
public sealed class UpdatePersonRequestDto
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

