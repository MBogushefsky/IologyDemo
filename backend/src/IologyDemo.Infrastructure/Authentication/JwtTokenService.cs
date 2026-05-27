using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace IologyDemo.Infrastructure.Authentication;

public sealed class JwtTokenService(
    IOptions<JwtOptions> options,
    ITokenHasher tokenHasher) : IJwtTokenService
{
    private readonly JwtOptions _options = options?.Value
        ?? throw new ArgumentNullException(nameof(options));
    private readonly ITokenHasher _tokenHasher = tokenHasher
        ?? throw new ArgumentNullException(nameof(tokenHasher));

    public AccessTokenResult IssueAccessToken(User user, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(user);

        DateTimeOffset expires = nowUtc.AddMinutes(_options.AccessTokenLifetimeMinutes);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.Value.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email.Value),
            new(JwtRegisteredClaimNames.GivenName, user.FullName.FirstName),
            new(JwtRegisteredClaimNames.FamilyName, user.FullName.LastName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Iat,
                nowUtc.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64),
        ];

        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(_options.SigningKey));
        SigningCredentials creds = new(key, SecurityAlgorithms.HmacSha256);

        JwtSecurityToken token = new(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: nowUtc.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        string written = new JwtSecurityTokenHandler().WriteToken(token);
        return new AccessTokenResult(written, expires);
    }

    public RefreshTokenResult IssueRefreshToken(DateTimeOffset nowUtc)
    {
        DateTimeOffset expires = nowUtc.AddDays(_options.RefreshTokenLifetimeDays);
        byte[] bytes = RandomNumberGenerator.GetBytes(64);
        string token = Base64UrlEncoder.Encode(bytes);
        string hash = _tokenHasher.Hash(token);
        return new RefreshTokenResult(token, hash, expires);
    }
}
