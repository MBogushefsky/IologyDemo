using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Application.Users.Commands.RegisterUser;
using IologyDemo.Application.Users.Dtos;
using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Tests.Users;

public sealed class RegisterUserHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static (RegisterUserHandler handler, StubDbContext db, IPasswordHasher hasher) BuildSut()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns(call => "hashed:" + call.Arg<string>());
        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);
        return (new RegisterUserHandler(db, hasher, clock), db, hasher);
    }

    [Fact]
    public async Task Happy_path_creates_user_and_returns_dto()
    {
        var (handler, db, hasher) = BuildSut();
        var command = new RegisterUserCommand("test@example.com", "Ada", "Lovelace", "SecurePass!1234");

        Result<UserDto> result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Email.Should().Be("test@example.com");
        result.Value.FirstName.Should().Be("Ada");
        db.Users.Should().ContainSingle(u => u.Email.Value == "test@example.com");
        hasher.Received(1).Hash("SecurePass!1234");
    }

    [Fact]
    public async Task Existing_email_returns_conflict()
    {
        var (handler, db, _) = BuildSut();
        User existing = User.Register(
            Email.Create("test@example.com").Value,
            FullName.Create("Existing", "User").Value,
            PasswordHash.FromHashed("$pwd$").Value,
            Now.AddDays(-1));
        db.Users.Add(existing);
        await db.SaveChangesAsync(CancellationToken.None);

        Result<UserDto> result = await handler.Handle(
            new RegisterUserCommand("test@example.com", "Ada", "Lovelace", "SecurePass!1234"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.EmailAlreadyInUse");
    }

    [Fact]
    public async Task Existing_email_path_still_runs_password_hasher_to_defeat_enumeration()
    {
        // Timing-attack mitigation: the duplicate-email path must run the same PBKDF2 work
        // as the new-account path, otherwise response-time difference leaks which emails are
        // registered. If a refactor moves the hash call back after the email check, this
        // assertion fails and protects the mitigation.
        var (handler, db, hasher) = BuildSut();
        User existing = User.Register(
            Email.Create("dupe@example.com").Value,
            FullName.Create("Existing", "User").Value,
            PasswordHash.FromHashed("$pwd$").Value,
            Now.AddDays(-1));
        db.Users.Add(existing);
        await db.SaveChangesAsync(CancellationToken.None);

        Result<UserDto> result = await handler.Handle(
            new RegisterUserCommand("dupe@example.com", "Ada", "Lovelace", "user-supplied-password"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        hasher.Received(1).Hash("user-supplied-password");
    }

    [Fact]
    public async Task Invalid_email_format_returns_validation_error()
    {
        var (handler, _, _) = BuildSut();

        Result<UserDto> result = await handler.Handle(
            new RegisterUserCommand("not-an-email", "Ada", "Lovelace", "SecurePass!1234"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Email.InvalidFormat");
    }
}
