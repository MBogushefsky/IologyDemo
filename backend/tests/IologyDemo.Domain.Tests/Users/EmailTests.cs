using IologyDemo.Domain.Users;

namespace IologyDemo.Domain.Tests.Users;

public sealed class EmailTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("First.Last+tag@sub.example.io")]
    [InlineData("a@b.co")]
    public void Create_ValidInput_Succeeds(string value)
    {
        Result<Email> result = Email.Create(value);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(value.ToLowerInvariant());
    }

    [Fact]
    public void Create_TrimsAndLowercases()
    {
        Result<Email> result = Email.Create("  USER@Example.COM ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("user@example.com");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_EmptyOrWhitespace_Fails(string? input)
    {
        Result<Email> result = Email.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Email.Empty");
    }

    [Theory]
    [InlineData("no-at-sign")]
    [InlineData("two@@signs.com")]
    [InlineData("user @space.com")]
    [InlineData("no-tld@example")]
    public void Create_BadFormat_Fails(string input)
    {
        Result<Email> result = Email.Create(input);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Email.InvalidFormat");
    }

    [Fact]
    public void Create_OverMaxLength_Fails()
    {
        string local = new('a', Email.MaxLength);
        string tooLong = local + "@x.co";

        Result<Email> result = Email.Create(tooLong);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Email.TooLong");
    }

    [Fact]
    public void Equality_NormalizesCaseAndWhitespace()
    {
        Email a = Email.Create("Foo@Bar.com").Value;
        Email b = Email.Create("foo@bar.com").Value;

        a.Should().Be(b);
    }
}
