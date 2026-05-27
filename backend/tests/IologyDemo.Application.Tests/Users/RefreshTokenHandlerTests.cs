using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Application.Users.Commands.LoginUser;
using IologyDemo.Application.Users.Commands.RefreshToken;
using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Tests.Users;

public sealed class RefreshTokenHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static (RefreshTokenHandler handler, StubDbContext db, ITokenHasher hasher, IJwtTokenService tokens) BuildSut()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        ITokenHasher hasher = Substitute.For<ITokenHasher>();
        IJwtTokenService tokens = Substitute.For<IJwtTokenService>();
        tokens.IssueAccessToken(Arg.Any<User>(), Arg.Any<DateTimeOffset>())
            .Returns(new AccessTokenResult("access.jwt", Now.AddMinutes(15)));
        tokens.IssueRefreshToken(Arg.Any<DateTimeOffset>())
            .Returns(new RefreshTokenResult("new-token", "new-hash", Now.AddDays(14)));
        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);
        return (new RefreshTokenHandler(db, hasher, tokens, clock), db, hasher, tokens);
    }

    [Fact]
    public async Task Unknown_refresh_token_returns_NotFound()
    {
        var (handler, _, hasher, _) = BuildSut();
        hasher.Hash("unknown").Returns("unknown-hash");

        Result<AuthTokenResponse> result = await handler.Handle(
            new RefreshTokenCommand("unknown"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.RefreshTokenNotFound");
    }

    [Fact]
    public async Task Disabled_user_with_valid_token_returns_Disabled()
    {
        var (handler, db, hasher, _) = BuildSut();
        User user = User.Register(
            Email.Create("u@example.com").Value,
            FullName.Create("U", "U").Value,
            PasswordHash.FromHashed("$h$").Value,
            Now.AddDays(-1));
        user.IssueRefreshToken("stored-hash", Now.AddDays(7), Now);
        user.Disable(Now);
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);
        hasher.Hash("presented").Returns("stored-hash");

        Result<AuthTokenResponse> result = await handler.Handle(
            new RefreshTokenCommand("presented"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.Disabled");
    }
}
