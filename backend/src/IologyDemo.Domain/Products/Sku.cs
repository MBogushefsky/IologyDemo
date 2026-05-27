using System.Text.RegularExpressions;
using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Products;

public sealed partial class Sku : ValueObject
{
    public const int MaxLength = 32;

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9\-]{1,31}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex SkuRegex();

    private Sku(string value) => Value = value;

    public string Value { get; }

    public static Result<Sku> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return SkuErrors.Empty;
        }
        string normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > MaxLength)
        {
            return SkuErrors.TooLong(MaxLength);
        }
        if (!SkuRegex().IsMatch(normalized))
        {
            return SkuErrors.InvalidFormat;
        }
        return new Sku(normalized);
    }

    public override string ToString() => Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}

internal static class SkuErrors
{
    public static readonly Error Empty = Error.Validation("Sku.Empty", "SKU must not be empty.");
    public static readonly Error InvalidFormat = Error.Validation(
        "Sku.InvalidFormat",
        "SKU may only contain uppercase letters, digits, and hyphens; it must start with a letter or digit.");
    public static Error TooLong(int max) => Error.Validation("Sku.TooLong", $"SKU must be {max} characters or fewer.");
}
