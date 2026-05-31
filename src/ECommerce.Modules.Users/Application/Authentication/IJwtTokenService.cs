using ECommerce.Modules.Users.Domain.Users;

namespace ECommerce.Modules.Users.Application.Authentication;

public interface IJwtTokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(User user);
    string CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
