using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Users;
using IologyDemo.Infrastructure.Authentication;
using Microsoft.Extensions.Options;

namespace IologyDemo.Infrastructure.Tests.Authentication;

public sealed class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);
    private const string Issuer = "https://test.example/auth";
    private const string Audience = "https://test.example/api";
    private const string SigningKey = "test-signing-key-must-be-at-least-32-characters-long-for-hmac-sha256";

    private static JwtTokenService BuildSut(out ITokenHasher hasher)
    {
        hasher = new Sha256TokenHasher();
        IOptions<JwtOptions> options = Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Issuer = Issuer,
            Audience = Audience,
            SigningKey = SigningKey,
            AccessTokenLifetimeMinutes = 15,
            RefreshTokenLifetimeDays = 14,
        });
        return new JwtTokenService(options, hasher);
    }

    private static User MakeUser(UserRole role = UserRole.Customer) => User.Register(
        Email.Create("subject@example.com").Value,
        FullName.Create("Sub", "Ject").Value,
        PasswordHash.FromHashed("$hash$").Value,
        Now,
        role);

    [Fact]
    public void IssueAccessToken_produces_valid_HS256_jwt_with_expected_claims()
    {
        JwtTokenService sut = BuildSut(out _);
        User user = MakeUser(UserRole.Admin);

        AccessTokenResult result = sut.IssueAccessToken(user, Now);

        JwtSecurityToken parsed = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        parsed.Issuer.Should().Be(Issuer);
        parsed.Audiences.Should().ContainSingle().Which.Should().Be(Audience);
        parsed.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == user.Id.Value.ToString());
        parsed.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == user.Email.Value);
        parsed.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        parsed.SignatureAlgorithm.Should().Be("HS256");
    }

    [Fact]
    public void IssueAccessToken_expiry_matches_configured_lifetime()
    {
        JwtTokenService sut = BuildSut(out _);
        User user = MakeUser();

        AccessTokenResult result = sut.IssueAccessToken(user, Now);

        result.ExpiresAtUtc.Should().Be(Now.AddMinutes(15));
        JwtSecurityToken parsed = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        parsed.ValidTo.Should().BeCloseTo(Now.AddMinutes(15).UtcDateTime, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Each_access_token_has_a_unique_jti()
    {
        JwtTokenService sut = BuildSut(out _);
        User user = MakeUser();

        AccessTokenResult a = sut.IssueAccessToken(user, Now);
        AccessTokenResult b = sut.IssueAccessToken(user, Now);

        string aJti = new JwtSecurityTokenHandler().ReadJwtToken(a.Token).Id;
        string bJti = new JwtSecurityTokenHandler().ReadJwtToken(b.Token).Id;
        aJti.Should().NotBe(bJti);
    }

    [Fact]
    public void IssueRefreshToken_produces_unique_random_token_with_hash()
    {
        JwtTokenService sut = BuildSut(out ITokenHasher hasher);

        RefreshTokenResult a = sut.IssueRefreshToken(Now);
        RefreshTokenResult b = sut.IssueRefreshToken(Now);

        a.Token.Should().NotBe(b.Token);
        a.TokenHash.Should().Be(hasher.Hash(a.Token));
        a.ExpiresAtUtc.Should().Be(Now.AddDays(14));
    }

    [Fact]
    public void Ctor_rejects_null_options()
    {
        Action act = () => _ = new JwtTokenService(null!, new Sha256TokenHasher());

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Ctor_rejects_null_token_hasher()
    {
        IOptions<JwtOptions> options = Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Issuer = Issuer,
            Audience = Audience,
            SigningKey = SigningKey,
        });

        Action act = () => _ = new JwtTokenService(options, null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void IssueAccessToken_rejects_null_user()
    {
        JwtTokenService sut = BuildSut(out _);

        Action act = () => sut.IssueAccessToken(null!, Now);

        act.Should().Throw<ArgumentNullException>();
    }
}
