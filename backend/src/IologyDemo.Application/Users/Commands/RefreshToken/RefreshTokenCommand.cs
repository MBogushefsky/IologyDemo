using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Users.Commands.LoginUser;
using IologyDemo.Domain.Users;
using IologyDemo.Domain.Users.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Users.Commands.RefreshToken;

public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<Result<AuthTokenResponse>>;

public sealed class RefreshTokenValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class RefreshTokenHandler(
    IApplicationDbContext db,
    ITokenHasher tokenHasher,
    IJwtTokenService tokenService,
    IDateTime dateTime) : IRequestHandler<RefreshTokenCommand, Result<AuthTokenResponse>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly ITokenHasher _hasher = tokenHasher;
    private readonly IJwtTokenService _tokens = tokenService;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<AuthTokenResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string presentedHash = _hasher.Hash(request.RefreshToken);

        User? user = await _db.Users
            .FirstOrDefaultAsync(
                u => u.RefreshTokens.Any(t => t.TokenHash == presentedHash),
                cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return UserErrors.RefreshTokenNotFound;
        }
        if (user.Status == UserStatus.Disabled)
        {
            return UserErrors.Disabled;
        }

        DateTimeOffset now = _dateTime.UtcNow;
        AccessTokenResult access = _tokens.IssueAccessToken(user, now);
        RefreshTokenResult newRefresh = _tokens.IssueRefreshToken(now);

        Result<Domain.Users.RefreshToken> rotated = user.RotateRefreshToken(
            presentedHash, newRefresh.TokenHash, newRefresh.ExpiresAtUtc, now);

        if (rotated.IsFailure)
        {
            return rotated.Error;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new AuthTokenResponse(
            access.Token, access.ExpiresAtUtc,
            newRefresh.Token, newRefresh.ExpiresAtUtc);
    }
}
