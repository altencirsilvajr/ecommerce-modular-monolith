using ECommerce.Modules.Users.Domain.Users;
using ECommerce.Modules.Users.Infrastructure.Persistence;
using ECommerce.Shared.Results;
using ECommerce.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Modules.Users.Application.Authentication;

internal sealed class UserAuthenticationService : IUserAuthenticationService
{
    private static readonly Error EmailAlreadyRegistered = new("Users.EmailAlreadyRegistered", "Email is already registered.");
    private static readonly Error InvalidCredentials = new("Users.InvalidCredentials", "Invalid email or password.");
    private static readonly Error InvalidPassword = new("Users.InvalidPassword", "Password is required.");
    private static readonly Error InvalidRefreshToken = new("Users.InvalidRefreshToken", "Refresh token is invalid or expired.");
    private static readonly Error UserNotFound = new("Users.NotFound", "User was not found.");

    private readonly UsersDbContext _dbContext;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IClock _clock;
    private readonly JwtOptions _jwtOptions;

    public UserAuthenticationService(
        UsersDbContext dbContext,
        PasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService,
        IClock clock,
        IOptions<JwtOptions> jwtOptions)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _clock = clock;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return Result.Failure<AuthResponse>(InvalidPassword);
        }

        var email = NormalizeEmail(request.Email);
        if (await _dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return Result.Failure<AuthResponse>(EmailAlreadyRegistered);
        }

        var user = User.Create(email, "pending-password-hash", Role.Customer);
        var passwordHash = _passwordHasher.HashPassword(user, request.Password);
        user = User.Create(email, passwordHash, Role.Customer);

        var issuedTokens = IssueTokens(user);
        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(issuedTokens.Response);
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginUserRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var user = await _dbContext.Users
            .Include(existingUser => existingUser.RefreshTokens)
            .SingleOrDefaultAsync(existingUser => existingUser.Email == email, cancellationToken);

        if (user is null)
        {
            return Result.Failure<AuthResponse>(InvalidCredentials);
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return Result.Failure<AuthResponse>(InvalidCredentials);
        }

        var issuedTokens = IssueTokens(user);
        _dbContext.RefreshTokens.Add(issuedTokens.RefreshToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(issuedTokens.Response);
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var refreshToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (refreshToken is null || refreshToken.RevokedAt is not null || refreshToken.ExpiresAt <= _clock.UtcNow)
        {
            return Result.Failure<AuthResponse>(InvalidRefreshToken);
        }

        var user = await _dbContext.Users
            .Include(existingUser => existingUser.RefreshTokens)
            .SingleOrDefaultAsync(existingUser => existingUser.Id == refreshToken.UserId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<AuthResponse>(InvalidRefreshToken);
        }

        user.RevokeRefreshToken(tokenHash, _clock.UtcNow);
        var issuedTokens = IssueTokens(user);
        _dbContext.RefreshTokens.Add(issuedTokens.RefreshToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(issuedTokens.Response);
    }

    public async Task<Result> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default)
    {
        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var refreshToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (refreshToken is null)
        {
            return Result.Success();
        }

        var user = await _dbContext.Users
            .Include(existingUser => existingUser.RefreshTokens)
            .SingleOrDefaultAsync(existingUser => existingUser.Id == refreshToken.UserId, cancellationToken);

        user?.RevokeRefreshToken(tokenHash, _clock.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<UserProfileResponse>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var id = new UserId(userId);
        var user = await _dbContext.Users.SingleOrDefaultAsync(existingUser => existingUser.Id == id, cancellationToken);

        return user is null
            ? Result.Failure<UserProfileResponse>(UserNotFound)
            : Result.Success(ToProfile(user));
    }

    private IssuedTokens IssueTokens(User user)
    {
        var accessToken = _jwtTokenService.CreateAccessToken(user);
        var refreshToken = _jwtTokenService.CreateRefreshToken();
        var refreshTokenHash = _jwtTokenService.HashRefreshToken(refreshToken);
        var refreshTokenExpiresAt = _clock.UtcNow.AddDays(_jwtOptions.RefreshTokenDays);

        var storedRefreshToken = user.AddRefreshToken(refreshTokenHash, refreshTokenExpiresAt);

        return new IssuedTokens(
            new AuthResponse(accessToken.Token, refreshToken, accessToken.ExpiresAt, ToProfile(user)),
            storedRefreshToken);
    }

    private sealed record IssuedTokens(AuthResponse Response, RefreshToken RefreshToken);

    private static UserProfileResponse ToProfile(User user)
    {
        return new UserProfileResponse(user.Id.Value, user.Email, user.Role);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
