using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Common.Abstractions;

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAtUtc);

public sealed record RefreshTokenResult(string Token, string TokenHash, DateTimeOffset ExpiresAtUtc);

public interface IJwtTokenService
{
    public AccessTokenResult IssueAccessToken(User user, DateTimeOffset nowUtc);
    public RefreshTokenResult IssueRefreshToken(DateTimeOffset nowUtc);
}
