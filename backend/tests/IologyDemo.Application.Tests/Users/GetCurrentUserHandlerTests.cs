using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Application.Users.Dtos;
using IologyDemo.Application.Users.Queries.GetCurrentUser;
using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Tests.Users;

public sealed class GetCurrentUserHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Anonymous_caller_returns_NotFound()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns((UserId?)null);
        GetCurrentUserHandler handler = new(db, currentUser);

        Result<UserDto> result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.NotFound");
    }

    [Fact]
    public async Task Returns_dto_for_authenticated_user()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        User user = User.Register(
            Email.Create("u@example.com").Value,
            FullName.Create("U", "U").Value,
            PasswordHash.FromHashed("$h$").Value,
            Now);
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);

        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(user.Id);
        GetCurrentUserHandler handler = new(db, currentUser);

        Result<UserDto> result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Email.Should().Be("u@example.com");
    }

    [Fact]
    public async Task Stale_token_for_deleted_user_returns_NotFound()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(UserId.New());
        GetCurrentUserHandler handler = new(db, currentUser);

        Result<UserDto> result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.NotFound");
    }
}
