using IologyDemo.Domain.Users;

namespace IologyDemo.Api;

// Centralised role names used by [Authorize(Roles = ...)] attributes so a rename of the Domain enum
// surfaces at compile time. Constants must use string literals because attributes can't take method calls.
internal static class AuthRoles
{
    public const string Admin = nameof(UserRole.Admin);
    public const string Customer = nameof(UserRole.Customer);
}
