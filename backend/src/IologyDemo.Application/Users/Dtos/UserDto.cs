using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Users.Dtos;

public sealed record UserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    UserRole Role,
    UserStatus Status,
    DateTimeOffset CreatedAtUtc)
{
    public static UserDto FromDomain(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserDto(
            user.Id.Value,
            user.Email.Value,
            user.FullName.FirstName,
            user.FullName.LastName,
            user.Role,
            user.Status,
            user.CreatedAtUtc);
    }
}
