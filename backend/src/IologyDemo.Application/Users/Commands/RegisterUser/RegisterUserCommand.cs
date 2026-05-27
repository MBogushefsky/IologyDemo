using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Users.Dtos;
using IologyDemo.Domain.Users;
using IologyDemo.Domain.Users.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Users.Commands.RegisterUser;

public sealed record RegisterUserCommand(string Email, string FirstName, string LastName, string Password)
    : IRequest<Result<UserDto>>;

public sealed class RegisterUserValidator : AbstractValidator<RegisterUserCommand>
{
    public const int MinPasswordLength = 12;
    public const int MaxPasswordLength = 128;

    public RegisterUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(Email.MaxLength);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(FullName.MaxPartLength);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(FullName.MaxPartLength);
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(MinPasswordLength).WithMessage($"Password must be at least {MinPasswordLength} characters.")
            .MaximumLength(MaxPasswordLength)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.");
    }
}

public sealed class RegisterUserHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IDateTime dateTime) : IRequestHandler<RegisterUserCommand, Result<UserDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly IPasswordHasher _hasher = passwordHasher;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<UserDto>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<Email> emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure) return emailResult.Error;

        Result<FullName> nameResult = FullName.Create(request.FirstName, request.LastName);
        if (nameResult.IsFailure) return nameResult.Error;

        // Hash the password BEFORE the uniqueness check so both the duplicate-email and
        // new-account code paths pay the same PBKDF2 cost. Skipping the hash on the duplicate
        // path would leak account enumeration via response time — the same class of side channel
        // the login handler mitigates with its DummyHash dance.
        string hashed = _hasher.Hash(request.Password);
        Result<PasswordHash> hashResult = PasswordHash.FromHashed(hashed);
        if (hashResult.IsFailure) return hashResult.Error;

        bool emailTaken = await _db.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == emailResult.Value, cancellationToken)
            .ConfigureAwait(false);
        if (emailTaken)
        {
            return UserErrors.EmailAlreadyInUse;
        }

        User user = User.Register(emailResult.Value, nameResult.Value, hashResult.Value, _dateTime.UtcNow);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return UserDto.FromDomain(user);
    }
}
