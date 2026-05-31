using ECommerce.Shared.Domain;

namespace ECommerce.Modules.Users.Domain.Users;

public sealed class User : AggregateRoot<UserId>
{
    private readonly List<RefreshToken> _refreshTokens = [];

    private User()
    {
        Email = string.Empty;
        PasswordHash = string.Empty;
    }

    private User(UserId id, string email, string passwordHash, Role role)
        : base(id)
    {
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
    }

    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public Role Role { get; private set; }
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public static User Create(string email, string passwordHash, Role role)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        if (!email.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("Email format is invalid.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        return new User(UserId.New(), email.Trim().ToLowerInvariant(), passwordHash, role);
    }

    public RefreshToken AddRefreshToken(string tokenHash, DateTimeOffset expiresAt)
    {
        var refreshToken = RefreshToken.Create(Id, tokenHash, expiresAt);
        _refreshTokens.Add(refreshToken);

        return refreshToken;
    }

    public bool RevokeRefreshToken(string tokenHash, DateTimeOffset revokedAt)
    {
        var refreshToken = _refreshTokens.SingleOrDefault(token => token.TokenHash == tokenHash && token.RevokedAt is null);
        if (refreshToken is null)
        {
            return false;
        }

        refreshToken.Revoke(revokedAt);
        return true;
    }
}
