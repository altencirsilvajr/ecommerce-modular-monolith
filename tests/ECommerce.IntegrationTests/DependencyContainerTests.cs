using ECommerce.Modules.Catalog.Infrastructure.Persistence;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using ECommerce.Modules.Users.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace ECommerce.IntegrationTests;

public sealed class DependencyContainerTests
{
    [TestcontainersFact]
    public async Task PostgreSql_Redis_and_RabbitMq_containers_should_start_and_support_module_migrations()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("ecommerce")
            .WithUsername("ecommerce")
            .WithPassword("ecommerce")
            .Build();

        await using var redis = new RedisBuilder("redis:7-alpine")
            .Build();

        await using var rabbitMq = new RabbitMqBuilder("rabbitmq:3-management-alpine")
            .Build();

        await postgres.StartAsync();
        await redis.StartAsync();
        await rabbitMq.StartAsync();

        await ApplyModuleMigrationsAsync(postgres.GetConnectionString());

        postgres.GetConnectionString().Should().Contain("Database=ecommerce");
        redis.GetConnectionString().Should().NotBeNullOrWhiteSpace();
        rabbitMq.GetConnectionString().Should().NotBeNullOrWhiteSpace();
    }

    private static async Task ApplyModuleMigrationsAsync(string connectionString)
    {
        await using var users = new UsersDbContext(new DbContextOptionsBuilder<UsersDbContext>().UseNpgsql(connectionString).Options);
        await using var catalog = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(connectionString).Options);
        await using var orders = new OrdersDbContext(new DbContextOptionsBuilder<OrdersDbContext>().UseNpgsql(connectionString).Options);
        await using var inventory = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(connectionString).Options);
        await using var payments = new PaymentsDbContext(new DbContextOptionsBuilder<PaymentsDbContext>().UseNpgsql(connectionString).Options);

        await users.Database.MigrateAsync();
        await catalog.Database.MigrateAsync();
        await orders.Database.MigrateAsync();
        await inventory.Database.MigrateAsync();
        await payments.Database.MigrateAsync();
    }
}
