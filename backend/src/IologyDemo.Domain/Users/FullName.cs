using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Users;

public sealed class FullName : ValueObject
{
    public const int MaxPartLength = 100;

    private FullName(string firstName, string lastName)
    {
        FirstName = firstName;
        LastName = lastName;
    }

    // EF Core materialization (kept private; consumers use Create).
    private FullName()
    {
        FirstName = string.Empty;
        LastName = string.Empty;
    }

    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Display => $"{FirstName} {LastName}";

    public static Result<FullName> Create(string? firstName, string? lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            return FullNameErrors.FirstNameEmpty;
        }
        if (string.IsNullOrWhiteSpace(lastName))
        {
            return FullNameErrors.LastNameEmpty;
        }

        string first = firstName.Trim();
        string last = lastName.Trim();

        if (first.Length > MaxPartLength)
        {
            return FullNameErrors.FirstNameTooLong(MaxPartLength);
        }
        if (last.Length > MaxPartLength)
        {
            return FullNameErrors.LastNameTooLong(MaxPartLength);
        }

        return new FullName(first, last);
    }

    public override string ToString() => Display;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return FirstName;
        yield return LastName;
    }
}

internal static class FullNameErrors
{
    public static readonly Error FirstNameEmpty = Error.Validation("FullName.FirstNameEmpty", "First name must not be empty.");
    public static readonly Error LastNameEmpty = Error.Validation("FullName.LastNameEmpty", "Last name must not be empty.");
    public static Error FirstNameTooLong(int max) =>
        Error.Validation("FullName.FirstNameTooLong", $"First name must be {max} characters or fewer.");
    public static Error LastNameTooLong(int max) =>
        Error.Validation("FullName.LastNameTooLong", $"Last name must be {max} characters or fewer.");
}
