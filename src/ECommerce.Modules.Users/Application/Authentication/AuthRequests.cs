namespace ECommerce.Modules.Users.Application.Authentication;

public sealed record RegisterUserRequest(string Email, string Password);

public sealed record LoginUserRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);
