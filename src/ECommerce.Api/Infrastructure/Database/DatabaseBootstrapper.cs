using ECommerce.Modules.Catalog.Infrastructure.Persistence;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using ECommerce.Modules.Users.Application.Authentication;
using ECommerce.Modules.Users.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Api.Infrastructure.Database;

internal static class DatabaseBootstrapper
{
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.AutoMigrate)
        {
            return;
        }

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseBootstrapper");

        await MigrateAsync<UsersDbContext>(scope.ServiceProvider, logger);
        await MigrateAsync<CatalogDbContext>(scope.ServiceProvider, logger);
        await MigrateAsync<OrdersDbContext>(scope.ServiceProvider, logger);
        await MigrateAsync<InventoryDbContext>(scope.ServiceProvider, logger);
        await MigrateAsync<PaymentsDbContext>(scope.ServiceProvider, logger);

        await scope.ServiceProvider.GetRequiredService<IAdminUserSeeder>().SeedAsync();
    }

    private static async Task MigrateAsync<TDbContext>(IServiceProvider serviceProvider, ILogger logger)
        where TDbContext : DbContext
    {
        var dbContext = serviceProvider.GetRequiredService<TDbContext>();
        logger.LogInformation("Applying migrations for {DbContext}", typeof(TDbContext).Name);
        await dbContext.Database.MigrateAsync();
    }
}
