using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace IologyDemo.Infrastructure.Authentication;

// Wraps the framework PasswordHasher<TUser> (V3: PBKDF2-HMAC-SHA512) so the Application layer
// depends only on the IPasswordHasher abstraction. Iteration count is set explicitly to OWASP's
// 2025 recommendation for PBKDF2-HMAC-SHA512 (210k), above the framework default of 100k. The
// sentinel User instance is a TUser placeholder — the hasher does not inspect its fields.
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    public const int IterationCount = 210_000;

    private static readonly User Sentinel = User.Register(
        Email.Create("sentinel@example.com").Value,
        FullName.Create("Sentinel", "User").Value,
        PasswordHash.FromHashed("$bootstrap$").Value,
        DateTimeOffset.UnixEpoch);

    private readonly PasswordHasher<User> _inner = new(
        Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = IterationCount,
        }));

    public string Hash(string plaintextPassword) =>
        _inner.HashPassword(Sentinel, plaintextPassword);

    public bool Verify(string plaintextPassword, string hashedPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword) || string.IsNullOrEmpty(plaintextPassword))
        {
            return false;
        }
        try
        {
            return _inner.VerifyHashedPassword(Sentinel, hashedPassword, plaintextPassword)
                is PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded;
        }
        catch (FormatException)
        {
            // Stored hash isn't valid Base64 (corrupted or pre-Identity format) — treat as no match.
            return false;
        }
    }
}
