using IologyDemo.Domain.Products;

namespace IologyDemo.Domain.Tests.Products;

public sealed class SkuTests
{
    [Theory]
    [InlineData("ABC-123", "ABC-123")]
    [InlineData("abc-123", "ABC-123")]
    [InlineData("  XYZ ", "XYZ")]
    public void Create_NormalizesAndValidates(string input, string expected)
    {
        Result<Sku> result = Sku.Create(input);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Empty_Fails(string? input)
    {
        Sku.Create(input).Error.Code.Should().Be("Sku.Empty");
    }

    [Theory]
    [InlineData("-ABC")]
    [InlineData("ABC@123")]
    [InlineData("A")]
    public void Create_BadFormat_Fails(string input)
    {
        Sku.Create(input).Error.Code.Should().Be("Sku.InvalidFormat");
    }

    [Fact]
    public void Create_TooLong_Fails()
    {
        string huge = new('A', Sku.MaxLength + 1);

        Sku.Create(huge).Error.Code.Should().Be("Sku.TooLong");
    }
}
