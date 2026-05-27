using IologyDemo.Domain.Users;

namespace IologyDemo.Domain.Tests.Users;

public sealed class FullNameTests
{
    [Fact]
    public void Create_Valid_Succeeds()
    {
        Result<FullName> result = FullName.Create("  Ada ", " Lovelace ");

        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Should().Be("Ada");
        result.Value.LastName.Should().Be("Lovelace");
        result.Value.Display.Should().Be("Ada Lovelace");
    }

    [Theory]
    [InlineData(null, "Last")]
    [InlineData("", "Last")]
    [InlineData("   ", "Last")]
    public void Create_MissingFirstName_Fails(string? first, string last)
    {
        Result<FullName> result = FullName.Create(first, last);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FullName.FirstNameEmpty");
    }

    [Theory]
    [InlineData("First", null)]
    [InlineData("First", "")]
    [InlineData("First", "   ")]
    public void Create_MissingLastName_Fails(string first, string? last)
    {
        Result<FullName> result = FullName.Create(first, last);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FullName.LastNameEmpty");
    }

    [Fact]
    public void Create_OverMaxLength_Fails()
    {
        string huge = new('a', FullName.MaxPartLength + 1);

        Result<FullName> first = FullName.Create(huge, "Last");
        Result<FullName> last = FullName.Create("First", huge);

        first.Error.Code.Should().Be("FullName.FirstNameTooLong");
        last.Error.Code.Should().Be("FullName.LastNameTooLong");
    }
}
