using System.Security.Claims;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Users;

namespace IologyDemo.Api.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private readonly IHttpContextAccessor _http = httpContextAccessor;

    private ClaimsPrincipal? Principal => _http.HttpContext?.User;

    public UserId? UserId
    {
        get
        {
            string? raw = Principal?.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out Guid id) ? new UserId(id) : null;
        }
    }

    public string? Email =>
        Principal?.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email)
        ?? Principal?.FindFirstValue(ClaimTypes.Email);

    public UserRole? Role
    {
        get
        {
            string? raw = Principal?.FindFirstValue(ClaimTypes.Role);
            return Enum.TryParse(raw, out UserRole role) ? role : null;
        }
    }

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
}
