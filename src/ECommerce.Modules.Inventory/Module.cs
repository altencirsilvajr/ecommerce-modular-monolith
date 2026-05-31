using ECommerce.Modules.Inventory.Application.Stock;
using ECommerce.Modules.Inventory.Infrastructure.Messaging.Consumers;
using ECommerce.Modules.Inventory.Infrastructure.Persistence;
using ECommerce.Modules.Inventory.Presentation.Endpoints;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Modules.Inventory;

public static class Module
{
    public static IServiceCollection AddInventoryModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ??
                               "Host=localhost;Port=5432;Database=ecommerce;Username=ecommerce;Password=ecommerce";

        services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<IValidator<AdjustStockRequest>, AdjustStockRequestValidator>();
        services.AddScoped<IIntegrationEventConsumer<OrderCreatedIntegrationEvent>, OrderCreatedIntegrationEventConsumer>();
        services.AddScoped<IIntegrationEventConsumer<PaymentApprovedIntegrationEvent>, PaymentApprovedIntegrationEventConsumer>();
        services.AddScoped<IIntegrationEventConsumer<PaymentRejectedIntegrationEvent>, PaymentRejectedIntegrationEventConsumer>();

        return services;
    }

    public static IEndpointRouteBuilder MapInventoryModuleEndpoints(this IEndpointRouteBuilder app)
    {
        return app.MapInventoryEndpoints();
    }
}
