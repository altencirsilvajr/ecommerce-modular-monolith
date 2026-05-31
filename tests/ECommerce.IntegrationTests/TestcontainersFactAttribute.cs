namespace ECommerce.IntegrationTests;

public sealed class TestcontainersFactAttribute : FactAttribute
{
    public TestcontainersFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("RUN_TESTCONTAINERS"),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            Skip = "Set RUN_TESTCONTAINERS=true to run dependency-backed Testcontainers tests.";
        }
    }
}
