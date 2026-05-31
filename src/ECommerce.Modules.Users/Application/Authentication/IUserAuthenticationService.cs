using ECommerce.Shared.Results;

namespace ECommerce.Modules.Users.Application.Authentication;

public interface IUserAuthenticationService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> LoginAsync(LoginUserRequest request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    Task<Result> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default);
    Task<Result<UserProfileResponse>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default);
}
