using IologyDemo.Domain.Products;

namespace IologyDemo.Domain.Tests.Products;

public sealed class MoneyTests
{
    [Fact]
    public void Create_Valid_Succeeds()
    {
        Result<Money> result = Money.Create(19.99m, "usd");

        result.IsSuccess.Should().BeTrue();
        result.Value.Amount.Should().Be(19.99m);
        result.Value.Currency.Should().Be("USD");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Create_NoCurrency_Fails(string? code)
    {
        Money.Create(1m, code).Error.Code.Should().Be("Money.CurrencyRequired");
    }

    [Fact]
    public void Create_NegativeAmount_Fails()
    {
        Money.Create(-0.01m, "USD").Error.Code.Should().Be("Money.NegativeAmount");
    }

    [Fact]
    public void Create_UnsupportedCurrency_Fails()
    {
        Money.Create(1m, "ZZZ").Error.Code.Should().Be("Money.UnsupportedCurrency");
    }

    [Fact]
    public void Create_TooManyFractionalDigits_Fails()
    {
        Money.Create(1.123456m, "USD").Error.Code.Should().Be("Money.TooManyFractionalDigits");
    }

    [Fact]
    public void Add_SameCurrency_Sums()
    {
        Money a = Money.Create(10m, "USD").Value;
        Money b = Money.Create(2.5m, "USD").Value;

        Result<Money> sum = a.Add(b);

        sum.IsSuccess.Should().BeTrue();
        sum.Value.Amount.Should().Be(12.5m);
    }

    [Fact]
    public void Add_DifferentCurrency_Fails()
    {
        Money a = Money.Create(10m, "USD").Value;
        Money b = Money.Create(2m, "EUR").Value;

        a.Add(b).Error.Code.Should().Be("Money.CurrencyMismatch");
    }

    [Fact]
    public void MultiplyBy_NonNegativeQuantity_Succeeds()
    {
        Money a = Money.Create(2m, "USD").Value;

        a.MultiplyBy(3).Value.Amount.Should().Be(6m);
        a.MultiplyBy(0).Value.Amount.Should().Be(0m);
    }

    [Fact]
    public void MultiplyBy_NegativeQuantity_Fails()
    {
        Money a = Money.Create(2m, "USD").Value;

        a.MultiplyBy(-1).Error.Code.Should().Be("Money.NegativeQuantity");
    }

    [Fact]
    public void Equality_StructuralByAmountAndCurrency()
    {
        Money a = Money.Create(2m, "USD").Value;
        Money b = Money.Create(2m, "usd").Value;

        a.Should().Be(b);
    }
}
