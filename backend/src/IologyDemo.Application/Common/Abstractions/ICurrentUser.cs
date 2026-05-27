using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Common.Abstractions;

public interface ICurrentUser
{
    public UserId? UserId { get; }
    public string? Email { get; }
    public UserRole? Role { get; }
    public bool IsAuthenticated { get; }
}
