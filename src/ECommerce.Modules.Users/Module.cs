using ECommerce.Modules.Users.Application.Authentication;
using ECommerce.Modules.Users.Domain.Users;
using ECommerce.Modules.Users.Infrastructure.Authentication;
using ECommerce.Modules.Users.Infrastructure.Persistence;
using ECommerce.Modules.Users.Presentation.Endpoints;
using ECommerce.Shared.Time;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Modules.Users;

public static class Module
{
    public static IServiceCollection AddUsersModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));

        var connectionString = configuration.GetConnectionString("Database") ??
                               "Host=localhost;Port=5432;Database=ecommerce;Username=ecommerce;Password=ecommerce";

        services.AddDbContext<UsersDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<PasswordHasher<User>>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IUserAuthenticationService, UserAuthenticationService>();
        services.AddScoped<IAdminUserSeeder, AdminUserSeeder>();
        services.AddScoped<IValidator<RegisterUserRequest>, RegisterUserRequestValidator>();
        services.AddScoped<IValidator<LoginUserRequest>, LoginUserRequestValidator>();
        services.AddScoped<IValidator<RefreshTokenRequest>, RefreshTokenRequestValidator>();
        services.AddScoped<IValidator<LogoutRequest>, LogoutRequestValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapUsersModuleEndpoints(this IEndpointRouteBuilder app)
    {
        return app.MapUsersEndpoints();
    }
}
