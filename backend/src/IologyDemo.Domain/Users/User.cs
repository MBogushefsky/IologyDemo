using IologyDemo.Domain.Common;
using IologyDemo.Domain.Users.DomainEvents;
using IologyDemo.Domain.Users.Errors;

namespace IologyDemo.Domain.Users;

public sealed class User : AggregateRoot<UserId>
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly List<RefreshToken> _refreshTokens = [];

    private User(
        UserId id,
        Email email,
        FullName fullName,
        PasswordHash passwordHash,
        UserRole role,
        UserStatus status,
        DateTimeOffset createdAtUtc) : base(id)
    {
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
        Role = role;
        Status = status;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Email Email { get; private set; }
    public FullName FullName { get; private set; }
    public PasswordHash PasswordHash { get; private set; }
    public UserRole Role { get; private set; }
    public UserStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTimeOffset? LockoutEndUtc { get; private set; }

    // Optimistic concurrency token — see Product.RowVersion for the same pattern.
    public byte[]? RowVersion { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public bool IsLockedOut(DateTimeOffset nowUtc) =>
        LockoutEndUtc is { } end && end > nowUtc;

    public static User Register(
        Email email,
        FullName fullName,
        PasswordHash passwordHash,
        DateTimeOffset nowUtc,
        UserRole role = UserRole.Customer)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(fullName);
        ArgumentNullException.ThrowIfNull(passwordHash);

        User user = new(
            UserId.New(),
            email,
            fullName,
            passwordHash,
            role,
            UserStatus.Active,
            nowUtc);

        user.RaiseDomainEvent(new UserRegisteredEvent(user.Id, email.Value, nowUtc));
        return user;
    }

    public void ChangeName(FullName newName, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(newName);
        if (FullName == newName)
        {
            return;
        }
        FullName = newName;
        UpdatedAtUtc = nowUtc;
    }

    public void ChangePassword(PasswordHash newPasswordHash, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(newPasswordHash);
        PasswordHash = newPasswordHash;
        UpdatedAtUtc = nowUtc;
        RaiseDomainEvent(new UserPasswordChangedEvent(Id, nowUtc));
        RevokeAllRefreshTokens(nowUtc);
    }

    public void Disable(DateTimeOffset nowUtc)
    {
        if (Status == UserStatus.Disabled)
        {
            return;
        }
        Status = UserStatus.Disabled;
        UpdatedAtUtc = nowUtc;
        RevokeAllRefreshTokens(nowUtc);
        RaiseDomainEvent(new UserDisabledEvent(Id, nowUtc));
    }

    public void Enable(DateTimeOffset nowUtc)
    {
        if (Status == UserStatus.Active)
        {
            return;
        }
        Status = UserStatus.Active;
        UpdatedAtUtc = nowUtc;
    }

    public void RegisterFailedLogin(DateTimeOffset nowUtc)
    {
        FailedLoginAttempts++;
        UpdatedAtUtc = nowUtc;
        if (FailedLoginAttempts >= MaxFailedLoginAttempts && LockoutEndUtc is null)
        {
            LockoutEndUtc = nowUtc + LockoutDuration;
            RaiseDomainEvent(new UserLockedOutEvent(Id, LockoutEndUtc.Value, nowUtc));
        }
    }

    public void RegisterSuccessfulLogin(DateTimeOffset nowUtc)
    {
        if (FailedLoginAttempts == 0 && LockoutEndUtc is null)
        {
            return;
        }
        FailedLoginAttempts = 0;
        LockoutEndUtc = null;
        UpdatedAtUtc = nowUtc;
    }

    public RefreshToken IssueRefreshToken(string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException("Token hash must not be empty.", nameof(tokenHash));
        }
        var token = RefreshToken.Issue(tokenHash, expiresAtUtc, nowUtc);
        _refreshTokens.Add(token);
        return token;
    }

    public Result<RefreshToken> RotateRefreshToken(
        string presentedTokenHash,
        string newTokenHash,
        DateTimeOffset newExpiresAtUtc,
        DateTimeOffset nowUtc)
    {
        RefreshToken? existing = _refreshTokens.Find(t => t.TokenHash == presentedTokenHash);
        if (existing is null)
        {
            return UserErrors.RefreshTokenNotFound;
        }
        if (!existing.IsActive(nowUtc))
        {
            return UserErrors.RefreshTokenInactive;
        }

        var replacement = RefreshToken.Issue(newTokenHash, newExpiresAtUtc, nowUtc);
        existing.Revoke(nowUtc, replacedByTokenHash: newTokenHash);
        _refreshTokens.Add(replacement);
        return replacement;
    }

    public Result RevokeRefreshToken(string tokenHash, DateTimeOffset nowUtc)
    {
        RefreshToken? existing = _refreshTokens.Find(t => t.TokenHash == tokenHash);
        if (existing is null)
        {
            return Result.Failure(UserErrors.RefreshTokenNotFound);
        }
        existing.Revoke(nowUtc);
        return Result.Success();
    }

    private void RevokeAllRefreshTokens(DateTimeOffset nowUtc)
    {
        foreach (RefreshToken token in _refreshTokens.Where(t => t.IsActive(nowUtc)))
        {
            token.Revoke(nowUtc);
        }
    }

    private User() : base(default!)
    {
        Email = null!;
        FullName = null!;
        PasswordHash = null!;
    }
}
