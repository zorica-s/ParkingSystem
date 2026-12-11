using System.Security.Cryptography;
using System.Text;

namespace Parking.Api.Security;

// API keys are stored only as SHA-256 hashes. When a request comes in,
// the received key is hashed and compared with the stored hash.
public static class ApiKeyHasher
{
    public static string Hash(string apiKey)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(apiKey)));
    }

    public static bool Matches(string apiKey, string storedHash)
    {
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Hash(apiKey)),
            Encoding.UTF8.GetBytes(storedHash));
    }
}
