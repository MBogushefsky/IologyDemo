using IologyDemo.Infrastructure.Authentication;

namespace IologyDemo.Infrastructure.Tests.Authentication;

public sealed class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_then_verify_returns_true_for_same_password()
    {
        string hashed = _hasher.Hash("super-secret-passphrase-1234!");

        _hasher.Verify("super-secret-passphrase-1234!", hashed).Should().BeTrue();
    }

    [Fact]
    public void Verify_rejects_wrong_password()
    {
        string hashed = _hasher.Hash("correct-passphrase-1234!");

        _hasher.Verify("incorrect-passphrase-1234!", hashed).Should().BeFalse();
    }

    [Fact]
    public void Two_hashes_of_same_password_differ_due_to_salt()
    {
        string a = _hasher.Hash("identical-password-1234!");
        string b = _hasher.Hash("identical-password-1234!");

        a.Should().NotBe(b, "PBKDF2 V3 includes a random salt so two hashes of the same password must differ");
    }

    [Fact]
    public void Hash_format_is_aspnet_identity_v3()
    {
        string hashed = _hasher.Hash("anything-1234!");

        byte[] bytes = Convert.FromBase64String(hashed);
        bytes[0].Should().Be(0x01, "V3 hashes are tagged with a 0x01 marker byte");
    }

    [Fact]
    public void Verify_treats_tampered_hash_as_invalid()
    {
        string hashed = _hasher.Hash("password-to-tamper-1234!");
        string tampered = hashed[..^4] + "AAAA";

        _hasher.Verify("password-to-tamper-1234!", tampered).Should().BeFalse();
    }

    [Fact]
    public void Verify_treats_garbage_hash_as_invalid()
    {
        _hasher.Verify("anything", "not-a-real-hash").Should().BeFalse();
    }
}
