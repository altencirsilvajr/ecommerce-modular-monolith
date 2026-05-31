using ECommerce.Modules.Orders.Application.Orders;
using ECommerce.Modules.Orders.Infrastructure.Messaging.Consumers;
using ECommerce.Modules.Orders.Infrastructure.Persistence;
using ECommerce.Modules.Orders.Presentation.Endpoints;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Modules.Orders;

public static class Module
{
    public static IServiceCollection AddOrdersModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ??
                               "Host=localhost;Port=5432;Database=ecommerce;Username=ecommerce;Password=ecommerce";

        services.AddDbContext<OrdersDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IValidator<CreateOrderRequest>, CreateOrderRequestValidator>();
        services.AddScoped<IIntegrationEventConsumer<StockReservedIntegrationEvent>, StockReservedIntegrationEventConsumer>();
        services.AddScoped<IIntegrationEventConsumer<StockReservationFailedIntegrationEvent>, StockReservationFailedIntegrationEventConsumer>();
        services.AddScoped<IIntegrationEventConsumer<PaymentApprovedIntegrationEvent>, PaymentApprovedIntegrationEventConsumer>();
        services.AddScoped<IIntegrationEventConsumer<PaymentRejectedIntegrationEvent>, PaymentRejectedIntegrationEventConsumer>();

        return services;
    }

    public static IEndpointRouteBuilder MapOrdersModuleEndpoints(this IEndpointRouteBuilder app)
    {
        return app.MapOrdersEndpoints();
    }
}
