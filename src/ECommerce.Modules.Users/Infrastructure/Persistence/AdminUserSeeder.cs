using ECommerce.Modules.Users.Application.Authentication;
using ECommerce.Modules.Users.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Modules.Users.Infrastructure.Persistence;

internal sealed class AdminUserSeeder : IAdminUserSeeder
{
    private readonly UsersDbContext _dbContext;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly AdminSeedOptions _options;

    public AdminUserSeeder(
        UsersDbContext dbContext,
        PasswordHasher<User> passwordHasher,
        IOptions<AdminSeedOptions> options)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _options = options.Value;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.Email) || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new InvalidOperationException("Seed admin email and password must be configured.");
        }

        var email = _options.Email.Trim().ToLowerInvariant();
        var exists = await _dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);
        if (exists)
        {
            return;
        }

        var user = User.Create(email, "pending-password-hash", Role.Admin);
        var passwordHash = _passwordHasher.HashPassword(user, _options.Password);
        var admin = User.Create(email, passwordHash, Role.Admin);

        _dbContext.Users.Add(admin);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
