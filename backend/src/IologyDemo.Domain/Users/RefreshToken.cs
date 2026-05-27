namespace IologyDemo.Domain.Users;

public sealed class RefreshToken
{
    private RefreshToken(Guid id, string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset createdAtUtc)
    {
        Id = id;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string TokenHash { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public bool IsActive(DateTimeOffset nowUtc) => RevokedAtUtc is null && !IsExpired(nowUtc);

    public bool IsExpired(DateTimeOffset nowUtc) => ExpiresAtUtc <= nowUtc;

    internal static RefreshToken Issue(string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset nowUtc) =>
        new(Guid.NewGuid(), tokenHash, expiresAtUtc, nowUtc);

    internal void Revoke(DateTimeOffset revokedAtUtc, string? replacedByTokenHash = null)
    {
        if (RevokedAtUtc is not null)
        {
            return;
        }
        RevokedAtUtc = revokedAtUtc;
        ReplacedByTokenHash = replacedByTokenHash;
    }

    private RefreshToken()
    {
        TokenHash = null!;
    }
}
