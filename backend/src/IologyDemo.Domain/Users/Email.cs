using System.Text.RegularExpressions;
using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Users;

public sealed partial class Email : ValueObject
{
    public const int MaxLength = 254;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex EmailRegex();

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Result<Email> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return EmailErrors.Empty;
        }

        string trimmed = value.Trim().ToLowerInvariant();

        if (trimmed.Length > MaxLength)
        {
            return EmailErrors.TooLong(MaxLength);
        }

        if (!EmailRegex().IsMatch(trimmed))
        {
            return EmailErrors.InvalidFormat;
        }

        return new Email(trimmed);
    }

    public override string ToString() => Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}

internal static class EmailErrors
{
    public static readonly Error Empty = Error.Validation("Email.Empty", "Email must not be empty.");
    public static readonly Error InvalidFormat = Error.Validation("Email.InvalidFormat", "Email format is invalid.");
    public static Error TooLong(int max) => Error.Validation("Email.TooLong", $"Email must be {max} characters or fewer.");
}
