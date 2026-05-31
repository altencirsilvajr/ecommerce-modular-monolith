namespace ECommerce.Modules.Users.Application.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "ecommerce";
    public string Audience { get; init; } = "ecommerce";
    public string SigningKey { get; init; } = "development-signing-key-change-me-please";
    public int AccessTokenMinutes { get; init; } = 15;
    public int RefreshTokenDays { get; init; } = 7;
}
