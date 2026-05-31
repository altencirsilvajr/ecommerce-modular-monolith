using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ECommerce.Modules.Users.Application.Authentication;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.IntegrationTests;

public sealed class AdminSeedTests
{
    [Fact]
    public async Task Should_seed_admin_user_when_enabled()
    {
        const string adminEmail = "seed-admin@test.com";
        const string adminPassword = "Password123!";

        await using var factory = new TestApiFactory()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["SeedAdmin:Enabled"] = "true",
                        ["SeedAdmin:Email"] = adminEmail,
                        ["SeedAdmin:Password"] = adminPassword
                    });
                });
            });

        using var scope = factory.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IAdminUserSeeder>();
        await seeder.SeedAsync();

        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/users/login", new
        {
            email = adminEmail,
            password = adminPassword
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("user").GetProperty("role").GetString().Should().Be("Admin");
    }
}
