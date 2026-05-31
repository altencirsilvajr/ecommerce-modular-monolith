using ECommerce.Modules.Users.Domain.Users;

namespace ECommerce.Modules.Users.Application.Authentication;

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    UserProfileResponse User);

public sealed record UserProfileResponse(Guid Id, string Email, Role Role);
