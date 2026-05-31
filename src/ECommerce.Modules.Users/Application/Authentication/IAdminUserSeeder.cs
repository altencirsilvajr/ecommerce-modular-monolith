namespace ECommerce.Modules.Users.Application.Authentication;

public interface IAdminUserSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
