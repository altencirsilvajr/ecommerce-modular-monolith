using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ECommerce.Api.Infrastructure.Database;
using ECommerce.Api.Infrastructure.Messaging;
using ECommerce.Api.Infrastructure.Observability;
using ECommerce.Api.Infrastructure.Outbox;
using ECommerce.Modules.Catalog;
using ECommerce.Modules.Inventory;
using ECommerce.Modules.Orders;
using ECommerce.Modules.Payments;
using ECommerce.Modules.Users;
using ECommerce.Modules.Users.Application.Authentication;
using ECommerce.Shared.Messaging;
using ECommerce.Shared.Observability;
using ECommerce.Shared.Web;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        if (context.HttpContext.Response.Headers.TryGetValue(CorrelationIdMiddleware.HeaderName, out var correlationId))
        {
            context.ProblemDetails.Extensions["correlationId"] = correlationId.ToString();
        }
    };
});
builder.Services.AddRazorPages();
builder.Services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.Configure<TelemetryOptions>(builder.Configuration.GetSection(TelemetryOptions.SectionName));
builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddInventoryModule(builder.Configuration);
builder.Services.AddOrdersModule(builder.Configuration);
builder.Services.AddPaymentsModule(builder.Configuration);
builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection(OutboxOptions.SectionName));
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<MassTransitHostOptions>(options =>
{
    options.WaitUntilStarted = false;
});
builder.Services.AddScoped<IEventBus, RabbitMqEventBus>();
builder.Services.AddHostedService<OutboxPublisherBackgroundService>();
builder.Services.AddMassTransit(bus =>
{
    bus.AddConsumer<OrderCreatedMassTransitConsumer>();
    bus.AddConsumer<StockReservedMassTransitConsumer>();
    bus.AddConsumer<StockReservationFailedMassTransitConsumer>();
    bus.AddConsumer<PaymentApprovedMassTransitConsumer>();
    bus.AddConsumer<PaymentRejectedMassTransitConsumer>();

    bus.UsingRabbitMq((context, cfg) =>
    {
        var options = builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>() ?? new RabbitMqOptions();
        cfg.Host(options.Host, options.VirtualHost, host =>
        {
            host.Username(options.Username);
            host.Password(options.Password);
        });

        cfg.ReceiveEndpoint("ecommerce.inventory.order-created", endpoint =>
        {
            endpoint.ConfigureConsumer<OrderCreatedMassTransitConsumer>(context);
        });

        cfg.ReceiveEndpoint("ecommerce.stock-reserved", endpoint =>
        {
            endpoint.ConfigureConsumer<StockReservedMassTransitConsumer>(context);
        });

        cfg.ReceiveEndpoint("ecommerce.orders.stock-reservation-failed", endpoint =>
        {
            endpoint.ConfigureConsumer<StockReservationFailedMassTransitConsumer>(context);
        });

        cfg.ReceiveEndpoint("ecommerce.payment-approved", endpoint =>
        {
            endpoint.ConfigureConsumer<PaymentApprovedMassTransitConsumer>(context);
        });

        cfg.ReceiveEndpoint("ecommerce.payment-rejected", endpoint =>
        {
            endpoint.ConfigureConsumer<PaymentRejectedMassTransitConsumer>(context);
        });
    });
});
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    options.InstanceName = "ecommerce:";
});
var telemetryOptions = builder.Configuration.GetSection(TelemetryOptions.SectionName).Get<TelemetryOptions>() ?? new TelemetryOptions();
var otlpEndpointConfigured = Uri.TryCreate(telemetryOptions.OtlpEndpoint, UriKind.Absolute, out var otlpEndpoint);

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(telemetryOptions.ServiceName))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddConsoleExporter();

        if (otlpEndpointConfigured)
        {
            tracing.AddOtlpExporter(options => options.Endpoint = otlpEndpoint!);
        }
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddConsoleExporter();

        if (otlpEndpointConfigured)
        {
            metrics.AddOtlpExporter(options => options.Endpoint = otlpEndpoint!);
        }
    });

var databaseConnectionString = builder.Configuration.GetConnectionString("Database")
                               ?? "Host=localhost;Port=5432;Database=ecommerce;Username=ecommerce;Password=ecommerce";
var redisConnectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
var rabbitMqOptions = builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>() ?? new RabbitMqOptions();

builder.Services
    .AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" })
    .AddCheck("outbox-worker", () => HealthCheckResult.Healthy("Outbox publisher background service is registered."), tags: new[] { "ready" })
    .AddNpgSql(databaseConnectionString, name: "postgres", tags: new[] { "ready" })
    .AddRedis(redisConnectionString, name: "redis", tags: new[] { "ready" })
    .AddRabbitMQ(BuildRabbitMqUri(rabbitMqOptions), name: "rabbitmq", tags: new[] { "ready" });

var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>() ?? new JwtOptions();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("CustomerOnly", policy => policy.RequireRole("Customer"));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        var correlationId = httpContext.RequestServices.GetRequiredService<ICorrelationIdAccessor>().CorrelationId;
        diagnosticContext.Set("CorrelationId", correlationId);
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
    };
});
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/v1/info", () => Results.Ok(new
{
    name = "E-commerce Modular Monolith",
    phase = "solution-structure-and-domain"
}));

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live"),
    ResponseWriter = WriteHealthResponseAsync
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponseAsync
});

app.MapUsersModuleEndpoints();
app.MapCatalogModuleEndpoints();
app.MapInventoryModuleEndpoints();
app.MapOrdersModuleEndpoints();
app.MapPaymentsModuleEndpoints();
app.MapRazorPages();

await app.MigrateDatabaseAsync();

app.Run();

static string BuildRabbitMqUri(RabbitMqOptions options)
{
    var username = Uri.EscapeDataString(options.Username);
    var password = Uri.EscapeDataString(options.Password);
    var virtualHost = options.VirtualHost == "/"
        ? string.Empty
        : Uri.EscapeDataString(options.VirtualHost.Trim('/'));

    return $"amqp://{username}:{password}@{options.Host}:5672/{virtualHost}";
}

static Task WriteHealthResponseAsync(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";

    var response = new
    {
        status = report.Status.ToString(),
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            description = entry.Value.Description,
            durationMilliseconds = entry.Value.Duration.TotalMilliseconds
        })
    };

    return context.Response.WriteAsync(JsonSerializer.Serialize(response));
}

public partial class Program;
