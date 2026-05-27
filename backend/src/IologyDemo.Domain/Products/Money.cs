using System.Globalization;
using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Products;

public sealed class Money : ValueObject
{
    public const int MaxFractionalDigits = 4;
    public const int MaxIntegralDigits = 18;

    private static readonly HashSet<string> SupportedCurrencyCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "USD", "EUR", "GBP", "CAD", "AUD", "JPY",
    };

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    // EF Core materialization (kept private; consumers use the factories).
    private Money()
    {
        Currency = string.Empty;
    }

    public decimal Amount { get; private set; }
    public string Currency { get; private set; }

    public static Result<Money> Create(decimal amount, string? currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            return MoneyErrors.CurrencyRequired;
        }
        string normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (!SupportedCurrencyCodes.Contains(normalizedCurrency))
        {
            return MoneyErrors.UnsupportedCurrency(normalizedCurrency);
        }
        if (amount < 0m)
        {
            return MoneyErrors.NegativeAmount;
        }
        decimal rounded = decimal.Round(amount, MaxFractionalDigits, MidpointRounding.ToEven);
        if (rounded != amount)
        {
            return MoneyErrors.TooManyFractionalDigits(MaxFractionalDigits);
        }
        return new Money(amount, normalizedCurrency);
    }

    public static Money Zero(string currency) => Create(0m, currency).Value;

    public Result<Money> Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Currency != other.Currency)
        {
            return MoneyErrors.CurrencyMismatch(Currency, other.Currency);
        }
        return Create(Amount + other.Amount, Currency);
    }

    public Result<Money> MultiplyBy(int quantity)
    {
        if (quantity < 0)
        {
            return MoneyErrors.NegativeQuantity;
        }
        return Create(Amount * quantity, Currency);
    }

    public override string ToString() => $"{Amount.ToString("0.####", CultureInfo.InvariantCulture)} {Currency}";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}

internal static class MoneyErrors
{
    public static readonly Error CurrencyRequired = Error.Validation("Money.CurrencyRequired", "Currency must be provided.");
    public static readonly Error NegativeAmount = Error.Validation("Money.NegativeAmount", "Money amount must be non-negative.");
    public static readonly Error NegativeQuantity = Error.Validation("Money.NegativeQuantity", "Quantity must be non-negative.");

    public static Error UnsupportedCurrency(string code) =>
        Error.Validation("Money.UnsupportedCurrency", $"Currency '{code}' is not supported.");

    public static Error CurrencyMismatch(string left, string right) =>
        Error.Conflict("Money.CurrencyMismatch", $"Cannot combine amounts in {left} and {right}.");

    public static Error TooManyFractionalDigits(int max) =>
        Error.Validation("Money.TooManyFractionalDigits", $"Money amount must have at most {max} fractional digits.");
}
