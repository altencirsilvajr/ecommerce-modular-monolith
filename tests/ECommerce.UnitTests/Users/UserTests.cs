using ECommerce.Modules.Users.Domain.Users;
using FluentAssertions;

namespace ECommerce.UnitTests.Users;

public sealed class UserTests
{
    [Fact]
    public void Should_create_customer_user()
    {
        var user = User.Create("CUSTOMER@Test.com", "hashed-password", Role.Customer);

        user.Id.Value.Should().NotBeEmpty();
        user.Email.Should().Be("customer@test.com");
        user.Role.Should().Be(Role.Customer);
        user.PasswordHash.Should().Be("hashed-password");
    }

    [Fact]
    public void Should_reject_invalid_email()
    {
        var act = () => User.Create("not-an-email", "hashed-password", Role.Customer);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Should_add_refresh_token()
    {
        var user = User.Create("customer@test.com", "hashed-password", Role.Customer);

        var refreshToken = user.AddRefreshToken("token-hash", DateTimeOffset.UtcNow.AddDays(7));

        refreshToken.UserId.Should().Be(user.Id);
        refreshToken.IsActive.Should().BeTrue();
        user.RefreshTokens.Should().ContainSingle();
    }

    [Fact]
    public void Should_revoke_refresh_token()
    {
        var user = User.Create("customer@test.com", "hashed-password", Role.Customer);
        user.AddRefreshToken("token-hash", DateTimeOffset.UtcNow.AddDays(7));

        var revoked = user.RevokeRefreshToken("token-hash", DateTimeOffset.UtcNow);

        revoked.Should().BeTrue();
        user.RefreshTokens.Single().IsActive.Should().BeFalse();
    }
}
