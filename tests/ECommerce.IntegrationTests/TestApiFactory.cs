using ECommerce.Modules.Catalog.Infrastructure.Persistence;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using ECommerce.Modules.Users.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ECommerce.IntegrationTests;

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IConfigureOptions<MassTransit.MassTransitHostOptions>>();

            ReplaceDbContext<UsersDbContext>(services);
            ReplaceDbContext<CatalogDbContext>(services);
            ReplaceDbContext<InventoryDbContext>(services);
            ReplaceDbContext<OrdersDbContext>(services);
            ReplaceDbContext<PaymentsDbContext>(services);

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            scope.ServiceProvider.GetRequiredService<UsersDbContext>().Database.EnsureCreated();
            scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.EnsureCreated();
            scope.ServiceProvider.GetRequiredService<InventoryDbContext>().Database.EnsureCreated();
            scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Database.EnsureCreated();
            scope.ServiceProvider.GetRequiredService<PaymentsDbContext>().Database.EnsureCreated();
        });
    }

    private static void ReplaceDbContext<TDbContext>(IServiceCollection services)
        where TDbContext : DbContext
    {
        var databaseName = $"ecommerce-{typeof(TDbContext).Name}-{Guid.NewGuid()}";

        services.RemoveAll<DbContextOptions<TDbContext>>();
        services.AddDbContext<TDbContext>(options => options.UseInMemoryDatabase(databaseName));
    }
}
