using IologyDemo.Domain.Users;

namespace IologyDemo.Domain.Tests.Users;

public sealed class PasswordHashTests
{
    [Fact]
    public void FromHashed_ValidHash_Succeeds()
    {
        Result<PasswordHash> result = PasswordHash.FromHashed("$bcrypt$abc");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("$bcrypt$abc");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void FromHashed_Empty_Fails(string? input)
    {
        Result<PasswordHash> result = PasswordHash.FromHashed(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PasswordHash.Empty");
    }

    [Fact]
    public void ToString_DoesNotLeakValue()
    {
        PasswordHash hash = PasswordHash.FromHashed("secret-hash-value").Value;

        hash.ToString().Should().Be("***");
        hash.ToString().Should().NotContain("secret-hash-value");
    }
}
