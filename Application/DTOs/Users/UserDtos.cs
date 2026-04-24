namespace Application.DTOs.Users;

public sealed record CreateUserRequestDto(string Username, string Password, string Role);

public sealed record UpdateUserRequestDto(
    string? Username,
    string? Password,
    string? Role,
    bool? IsActive);

public sealed record UserResponseDto(
    int Id,
    string Username,
    string Role,
    bool IsActive,
    DateTime CreateDate,
    DateTime? UpdateDate,
    DateTime? DeleteDate);

