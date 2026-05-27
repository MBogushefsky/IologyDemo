using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Users.Dtos;
using IologyDemo.Domain.Users;
using IologyDemo.Domain.Users.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Users.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<Result<UserDto>>;

public sealed class GetCurrentUserHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser) : IRequestHandler<GetCurrentUserQuery, Result<UserDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<UserDto>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return UserErrors.NotFound;
        }

        User? user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return UserErrors.NotFound;
        }

        return UserDto.FromDomain(user);
    }
}
