namespace Application.DTOs.Auth;

public record LoginRequestDto(string Username, string Password);

public record TokenResponseDto(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc);

public record RefreshRequestDto(string RefreshToken);

