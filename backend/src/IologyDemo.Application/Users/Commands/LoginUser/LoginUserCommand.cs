using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Users;
using IologyDemo.Domain.Users.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Users.Commands.LoginUser;

public sealed record LoginUserCommand(string Email, string Password) : IRequest<Result<AuthTokenResponse>>;

public sealed record AuthTokenResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);

public sealed class LoginUserValidator : AbstractValidator<LoginUserCommand>
{
    public LoginUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginUserHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IJwtTokenService tokenService,
    IDateTime dateTime) : IRequestHandler<LoginUserCommand, Result<AuthTokenResponse>>
{
    // Constant dummy hash used to normalize verify latency when no user is found, so login
    // response time cannot be used to enumerate which emails are registered.
    // This is a real V3 PBKDF2-HMAC-SHA512 hash of an unguessable random string.
    private const string DummyHash =
        "AQAAAAIAAYagAAAAEHbS7C6n2bI8gWqHsd6c5lP9q1pH4yE5oWQH9z8q2N7v3kVwT8c2Mh1n5dQ7yE6m4w==";

    private readonly IApplicationDbContext _db = db;
    private readonly IPasswordHasher _hasher = passwordHasher;
    private readonly IJwtTokenService _tokens = tokenService;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<AuthTokenResponse>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<Email> emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
        {
            // Still spend hash cycles so malformed emails don't fast-path detectably.
            _ = _hasher.Verify(request.Password, DummyHash);
            return UserErrors.InvalidCredentials;
        }

        DateTimeOffset now = _dateTime.UtcNow;

        User? user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == emailResult.Value, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            // Run a dummy verify so the response time for "unknown user" matches the time for
            // "known user with wrong password." Defends against user-enumeration via timing.
            _ = _hasher.Verify(request.Password, DummyHash);
            return UserErrors.InvalidCredentials;
        }

        // Always run the password verify before any state check so disabled/locked accounts
        // don't return faster than active accounts with a wrong password. Without this, an
        // attacker could distinguish three account states via response time:
        //   - unknown email → slow (DummyHash verify above)
        //   - known active user → slow (real verify here)
        //   - known disabled/locked user → previously fast (no verify) — closed by this branch
        bool passwordValid = _hasher.Verify(request.Password, user.PasswordHash.Value);

        if (user.Status == UserStatus.Disabled)
        {
            return UserErrors.Disabled;
        }

        if (user.IsLockedOut(now))
        {
            return UserErrors.LockedOut;
        }

        if (!passwordValid)
        {
            user.RegisterFailedLogin(now);
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return user.IsLockedOut(now)
                ? UserErrors.LockedOut
                : UserErrors.InvalidCredentials;
        }

        user.RegisterSuccessfulLogin(now);

        AccessTokenResult access = _tokens.IssueAccessToken(user, now);
        RefreshTokenResult refresh = _tokens.IssueRefreshToken(now);

        user.IssueRefreshToken(refresh.TokenHash, refresh.ExpiresAtUtc, now);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new AuthTokenResponse(
            access.Token, access.ExpiresAtUtc,
            refresh.Token, refresh.ExpiresAtUtc);
    }
}
