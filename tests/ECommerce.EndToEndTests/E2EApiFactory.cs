using ECommerce.Modules.Catalog.Infrastructure.Persistence;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Modules.Payments.Application.Payments;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using ECommerce.Modules.Users.Infrastructure.Persistence;
using ECommerce.Shared.Messaging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ECommerce.EndToEndTests;

public sealed class E2EApiFactory : WebApplicationFactory<Program>
{
    private readonly bool _paymentApproved;

    public E2EApiFactory(bool paymentApproved = true)
    {
        _paymentApproved = paymentApproved;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IDistributedCache>();
            services.RemoveAll<IFakePaymentGateway>();

            ReplaceDbContext<UsersDbContext>(services);
            ReplaceDbContext<CatalogDbContext>(services);
            ReplaceDbContext<InventoryDbContext>(services);
            ReplaceDbContext<OrdersDbContext>(services);
            ReplaceDbContext<PaymentsDbContext>(services);

            services.AddDistributedMemoryCache();
            services.AddSingleton<IFakePaymentGateway>(new DeterministicPaymentGateway(_paymentApproved));
        });
    }

    public async Task PumpOutboxAsync(CancellationToken cancellationToken = default)
    {
        for (var iteration = 0; iteration < 10; iteration++)
        {
            var processed = 0;

            processed += await ProcessPendingAsync<OrdersDbContext>(cancellationToken);
            processed += await ProcessPendingAsync<InventoryDbContext>(cancellationToken);
            processed += await ProcessPendingAsync<PaymentsDbContext>(cancellationToken);

            if (processed == 0)
            {
                return;
            }
        }
    }

    private async Task<int> ProcessPendingAsync<TDbContext>(CancellationToken cancellationToken)
        where TDbContext : DbContext
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
        var messages = await dbContext.Set<OutboxMessage>()
            .Where(message => message.Status == OutboxMessageStatus.Pending)
            .OrderBy(message => message.OccurredOn)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            await E2EOutboxDispatcher.DispatchAsync(scope.ServiceProvider, message, cancellationToken);
            message.MarkProcessed(DateTimeOffset.UtcNow);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return messages.Count;
    }

    private static void ReplaceDbContext<TDbContext>(IServiceCollection services)
        where TDbContext : DbContext
    {
        var databaseName = $"ecommerce-e2e-{typeof(TDbContext).Name}-{Guid.NewGuid()}";

        services.RemoveAll<DbContextOptions<TDbContext>>();
        services.AddDbContext<TDbContext>(options => options.UseInMemoryDatabase(databaseName));
    }

    private sealed class DeterministicPaymentGateway : IFakePaymentGateway
    {
        private readonly bool _approved;

        public DeterministicPaymentGateway(bool approved)
        {
            _approved = approved;
        }

        public Task<FakePaymentResult> ProcessAsync(Guid orderId, decimal amount, CancellationToken cancellationToken = default)
        {
            var reason = _approved
                ? "Payment approved by deterministic e2e gateway."
                : "Payment rejected by deterministic e2e gateway.";

            return Task.FromResult(new FakePaymentResult(_approved, reason));
        }
    }
}
