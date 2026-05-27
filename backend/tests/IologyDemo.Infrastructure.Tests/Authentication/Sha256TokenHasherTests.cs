using IologyDemo.Infrastructure.Authentication;

namespace IologyDemo.Infrastructure.Tests.Authentication;

public sealed class Sha256TokenHasherTests
{
    private readonly Sha256TokenHasher _hasher = new();

    [Fact]
    public void Hash_is_deterministic_for_identical_input()
    {
        string a = _hasher.Hash("the-same-refresh-token");
        string b = _hasher.Hash("the-same-refresh-token");

        a.Should().Be(b);
    }

    [Fact]
    public void Hash_differs_for_different_input()
    {
        string a = _hasher.Hash("token-a");
        string b = _hasher.Hash("token-b");

        a.Should().NotBe(b);
    }

    [Fact]
    public void Hash_returns_lowercase_hex_string_of_correct_length()
    {
        string hash = _hasher.Hash("any-input");

        hash.Should().MatchRegex("^[0-9a-f]{64}$", "SHA-256 hex is exactly 64 lowercase characters");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Hash_throws_on_empty_or_whitespace(string input)
    {
        Action act = () => _hasher.Hash(input);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Hash_throws_on_null()
    {
        Action act = () => _hasher.Hash(null!);

        act.Should().Throw<ArgumentException>();
    }
}
