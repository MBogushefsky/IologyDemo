using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using IologyDemo.Application.Common.Abstractions;

namespace IologyDemo.Infrastructure.Authentication;

public sealed class Sha256TokenHasher : ITokenHasher
{
    public string Hash(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        int written = SHA256.HashData(Encoding.UTF8.GetBytes(token), hash);
        if (written != SHA256.HashSizeInBytes)
        {
            throw new InvalidOperationException("Unexpected SHA-256 hash length.");
        }
        StringBuilder sb = new(hash.Length * 2);
        foreach (byte b in hash)
        {
            sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }
}
