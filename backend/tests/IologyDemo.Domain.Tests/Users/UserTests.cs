using IologyDemo.Domain.Users;
using IologyDemo.Domain.Users.DomainEvents;

namespace IologyDemo.Domain.Tests.Users;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static User MakeUser() =>
        User.Register(
            Email.Create("user@example.com").Value,
            FullName.Create("Test", "User").Value,
            PasswordHash.FromHashed("$pwd$1").Value,
            Now);

    [Fact]
    public void Register_AssignsFieldsAndRaisesEvent()
    {
        User user = MakeUser();

        user.Email.Value.Should().Be("user@example.com");
        user.FullName.Display.Should().Be("Test User");
        user.Role.Should().Be(UserRole.Customer);
        user.Status.Should().Be(UserStatus.Active);
        user.CreatedAtUtc.Should().Be(Now);
        user.DomainEvents.OfType<UserRegisteredEvent>().Should().ContainSingle();
    }

    [Fact]
    public void ChangeName_SameValue_DoesNotTouchUpdatedAt()
    {
        User user = MakeUser();
        DateTimeOffset originalUpdated = user.UpdatedAtUtc;
        FullName sameName = FullName.Create("Test", "User").Value;

        user.ChangeName(sameName, Now.AddMinutes(10));

        user.UpdatedAtUtc.Should().Be(originalUpdated);
    }

    [Fact]
    public void ChangeName_DifferentValue_UpdatesAndBumpsTimestamp()
    {
        User user = MakeUser();
        FullName newName = FullName.Create("New", "Name").Value;
        DateTimeOffset later = Now.AddMinutes(10);

        user.ChangeName(newName, later);

        user.FullName.Should().Be(newName);
        user.UpdatedAtUtc.Should().Be(later);
    }

    [Fact]
    public void ChangePassword_RaisesEventAndRevokesAllRefreshTokens()
    {
        User user = MakeUser();
        user.IssueRefreshToken("hash-1", Now.AddDays(7), Now);
        user.IssueRefreshToken("hash-2", Now.AddDays(7), Now);

        user.ChangePassword(PasswordHash.FromHashed("$pwd$2").Value, Now.AddMinutes(1));

        user.DomainEvents.OfType<UserPasswordChangedEvent>().Should().ContainSingle();
        user.RefreshTokens.Should().OnlyContain(t => t.RevokedAtUtc != null);
    }

    [Fact]
    public void Disable_TransitionsAndRevokesTokens()
    {
        User user = MakeUser();
        user.IssueRefreshToken("hash-1", Now.AddDays(7), Now);

        user.Disable(Now.AddMinutes(5));

        user.Status.Should().Be(UserStatus.Disabled);
        user.DomainEvents.OfType<UserDisabledEvent>().Should().ContainSingle();
        user.RefreshTokens.Single().RevokedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void Disable_AlreadyDisabled_NoOp()
    {
        User user = MakeUser();
        user.Disable(Now.AddMinutes(5));
        user.ClearDomainEvents();

        user.Disable(Now.AddMinutes(10));

        user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Enable_AfterDisable_RestoresActive()
    {
        User user = MakeUser();
        user.Disable(Now);

        user.Enable(Now.AddMinutes(1));

        user.Status.Should().Be(UserStatus.Active);
    }

    [Fact]
    public void IssueRefreshToken_WhitespaceHash_Throws()
    {
        User user = MakeUser();

        Action act = () => user.IssueRefreshToken("   ", Now.AddDays(7), Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RotateRefreshToken_UnknownPresented_ReturnsNotFound()
    {
        User user = MakeUser();

        Result<RefreshToken> rotated = user.RotateRefreshToken("missing", "new", Now.AddDays(7), Now);

        rotated.IsFailure.Should().BeTrue();
        rotated.Error.Code.Should().Be("User.RefreshTokenNotFound");
    }

    [Fact]
    public void RotateRefreshToken_Active_RevokesOldIssuesNew()
    {
        User user = MakeUser();
        user.IssueRefreshToken("old", Now.AddDays(7), Now);

        Result<RefreshToken> rotated = user.RotateRefreshToken("old", "new", Now.AddDays(7), Now.AddMinutes(1));

        rotated.IsSuccess.Should().BeTrue();
        rotated.Value.TokenHash.Should().Be("new");
        user.RefreshTokens.Should().Contain(t => t.TokenHash == "old" && t.RevokedAtUtc != null);
        user.RefreshTokens.Should().Contain(t => t.TokenHash == "new" && t.RevokedAtUtc == null);
    }

    [Fact]
    public void RotateRefreshToken_Revoked_ReturnsInactive()
    {
        User user = MakeUser();
        user.IssueRefreshToken("old", Now.AddDays(7), Now);
        user.RevokeRefreshToken("old", Now);

        Result<RefreshToken> rotated = user.RotateRefreshToken("old", "new", Now.AddDays(7), Now.AddMinutes(1));

        rotated.IsFailure.Should().BeTrue();
        rotated.Error.Code.Should().Be("User.RefreshTokenInactive");
    }

    [Fact]
    public void RevokeRefreshToken_Unknown_Fails()
    {
        User user = MakeUser();

        Result result = user.RevokeRefreshToken("missing", Now);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.RefreshTokenNotFound");
    }

    [Fact]
    public void IsLockedOut_DefaultUser_False()
    {
        User user = MakeUser();

        user.IsLockedOut(Now).Should().BeFalse();
    }

    [Fact]
    public void RegisterFailedLogin_BelowThreshold_DoesNotLock()
    {
        User user = MakeUser();

        for (int i = 0; i < User.MaxFailedLoginAttempts - 1; i++)
        {
            user.RegisterFailedLogin(Now.AddSeconds(i));
        }

        user.FailedLoginAttempts.Should().Be(User.MaxFailedLoginAttempts - 1);
        user.LockoutEndUtc.Should().BeNull();
        user.IsLockedOut(Now.AddSeconds(10)).Should().BeFalse();
    }

    [Fact]
    public void RegisterFailedLogin_AtThreshold_LocksOutAndEmitsEvent()
    {
        User user = MakeUser();
        user.ClearDomainEvents();

        for (int i = 0; i < User.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin(Now.AddSeconds(i));
        }

        user.LockoutEndUtc.Should().Be(Now.AddSeconds(User.MaxFailedLoginAttempts - 1) + User.LockoutDuration);
        user.IsLockedOut(Now).Should().BeTrue();
        user.DomainEvents.OfType<IologyDemo.Domain.Users.DomainEvents.UserLockedOutEvent>().Should().ContainSingle();
    }

    [Fact]
    public void RegisterFailedLogin_AfterLockout_DoesNotEmitDuplicateEvent()
    {
        User user = MakeUser();
        for (int i = 0; i < User.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin(Now.AddSeconds(i));
        }
        user.ClearDomainEvents();

        user.RegisterFailedLogin(Now.AddSeconds(10));

        user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void IsLockedOut_AfterLockoutEnds_False()
    {
        User user = MakeUser();
        for (int i = 0; i < User.MaxFailedLoginAttempts; i++)
        {
            user.RegisterFailedLogin(Now);
        }

        user.IsLockedOut(Now + User.LockoutDuration + TimeSpan.FromSeconds(1)).Should().BeFalse();
    }

    [Fact]
    public void RegisterSuccessfulLogin_ClearsFailedAttemptsAndLockout()
    {
        User user = MakeUser();
        user.RegisterFailedLogin(Now);
        user.RegisterFailedLogin(Now.AddSeconds(1));

        user.RegisterSuccessfulLogin(Now.AddSeconds(2));

        user.FailedLoginAttempts.Should().Be(0);
        user.LockoutEndUtc.Should().BeNull();
    }

    [Fact]
    public void RegisterSuccessfulLogin_NoPriorFailures_IsNoOp()
    {
        User user = MakeUser();
        DateTimeOffset originalUpdated = user.UpdatedAtUtc;

        user.RegisterSuccessfulLogin(Now.AddMinutes(10));

        user.UpdatedAtUtc.Should().Be(originalUpdated);
    }
}
