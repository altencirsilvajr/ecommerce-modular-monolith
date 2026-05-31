namespace ECommerce.Modules.Users.Application.Authentication;

public sealed class AdminSeedOptions
{
    public const string SectionName = "SeedAdmin";

    public bool Enabled { get; init; }
    public string Email { get; init; } = "admin@test.com";
    public string Password { get; init; } = "Password123!";
}
