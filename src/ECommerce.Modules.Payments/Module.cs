using ECommerce.Modules.Payments.Application.Payments;
using ECommerce.Modules.Payments.Infrastructure.Gateway;
using ECommerce.Modules.Payments.Infrastructure.Messaging.Consumers;
using ECommerce.Modules.Payments.Infrastructure.Persistence;
using ECommerce.Modules.Payments.Presentation.Endpoints;
using ECommerce.Shared.Events.Checkout;
using ECommerce.Shared.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Modules.Payments;

public static class Module
{
    public static IServiceCollection AddPaymentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ??
                               "Host=localhost;Port=5432;Database=ecommerce;Username=ecommerce;Password=ecommerce";

        services.AddDbContext<PaymentsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IFakePaymentGateway, FakePaymentGateway>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IIntegrationEventConsumer<StockReservedIntegrationEvent>, StockReservedIntegrationEventConsumer>();

        return services;
    }

    public static IEndpointRouteBuilder MapPaymentsModuleEndpoints(this IEndpointRouteBuilder app)
    {
        return app.MapPaymentsEndpoints();
    }
}
