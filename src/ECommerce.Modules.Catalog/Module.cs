using ECommerce.Modules.Catalog.Application.Products;
using ECommerce.Modules.Catalog.Infrastructure.Persistence;
using ECommerce.Modules.Catalog.Presentation.Endpoints;
using ECommerce.Shared.Contracts.Catalog;
using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Modules.Catalog;

public static class Module
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ??
                               "Host=localhost;Port=5432;Database=ecommerce;Username=ecommerce;Password=ecommerce";

        services.AddDbContext<CatalogDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
        services.AddScoped<IValidator<UpdateProductRequest>, UpdateProductRequestValidator>();
        services.AddScoped<IProductCatalog>(provider => provider.GetRequiredService<IProductService>() as IProductCatalog
            ?? throw new InvalidOperationException("Catalog product service must implement IProductCatalog."));

        return services;
    }

    public static IEndpointRouteBuilder MapCatalogModuleEndpoints(this IEndpointRouteBuilder app)
    {
        return app.MapCatalogEndpoints();
    }
}
