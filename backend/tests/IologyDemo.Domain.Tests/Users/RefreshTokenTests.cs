using IologyDemo.Domain.Users;

namespace IologyDemo.Domain.Tests.Users;

public sealed class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void IsExpired_AtOrAfterExpiry_ReturnsTrue()
    {
        User user = User.Register(
            Email.Create("u@example.com").Value,
            FullName.Create("U", "U").Value,
            PasswordHash.FromHashed("$h$").Value,
            Now);

        RefreshToken token = user.IssueRefreshToken("h", Now.AddMinutes(5), Now);

        token.IsExpired(Now.AddMinutes(5)).Should().BeTrue();
        token.IsExpired(Now.AddMinutes(4)).Should().BeFalse();
    }
}
