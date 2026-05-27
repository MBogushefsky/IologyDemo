using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Users;

public sealed class PasswordHash : ValueObject
{
    private PasswordHash(string value) => Value = value;

    public string Value { get; }

    public static Result<PasswordHash> FromHashed(string? hashedValue)
    {
        if (string.IsNullOrWhiteSpace(hashedValue))
        {
            return PasswordHashErrors.Empty;
        }
        return new PasswordHash(hashedValue);
    }

    public override string ToString() => "***";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}

internal static class PasswordHashErrors
{
    public static readonly Error Empty = Error.Validation("PasswordHash.Empty", "Password hash must not be empty.");
}
