using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Users;
using IologyDemo.Domain.Users.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Users.Commands.Logout;

public sealed record LogoutCommand(string RefreshToken) : IRequest<Result>;

public sealed class LogoutValidator : AbstractValidator<LogoutCommand>
{
    public LogoutValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class LogoutHandler(
    IApplicationDbContext db,
    ITokenHasher tokenHasher,
    IDateTime dateTime) : IRequestHandler<LogoutCommand, Result>
{
    private readonly IApplicationDbContext _db = db;
    private readonly ITokenHasher _hasher = tokenHasher;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string presentedHash = _hasher.Hash(request.RefreshToken);

        User? user = await _db.Users
            .FirstOrDefaultAsync(
                u => u.RefreshTokens.Any(t => t.TokenHash == presentedHash),
                cancellationToken)
            .ConfigureAwait(false);

        // Logout is idempotent. If the token doesn't match any user (already revoked, expired
        // and pruned, or fabricated), the desired post-state — "this token is not active" — is
        // already satisfied, so report success. Returning 404 here would confuse clients that
        // double-call logout (e.g. on tab close + explicit button press).
        if (user is null)
        {
            return Result.Success();
        }

        Result revoke = user.RevokeRefreshToken(presentedHash, _dateTime.UtcNow);
        // Same idempotency principle: if the token was found on a user but already revoked, the
        // operation is still a no-op success — the client's intent is satisfied.
        if (revoke.IsFailure)
        {
            return Result.Success();
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
