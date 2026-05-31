namespace ECommerce.Api.Infrastructure.Database;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public bool AutoMigrate { get; init; }
}
