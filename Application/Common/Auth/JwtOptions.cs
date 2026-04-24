namespace Application.Common.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "biblioteca-api";
    public string Audience { get; set; } = "biblioteca-admin";
    public string SigningKey { get; set; } = null!;
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 7;
}

