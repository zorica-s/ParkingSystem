using System.Security.Cryptography;
using System.Text;

namespace Bank.Api.Services;

public class CardSecurityService : ICardSecurityService
{
    private readonly byte[] encryptionKey;
    private readonly byte[] hashKey;
    private readonly byte[] cvvKey;

    // The keys are secrets, so they are kept in user secrets, not in appsettings.json (see README.md).
    public CardSecurityService(IConfiguration config)
    {
        encryptionKey = ReadKey(config, "Bank:CardEncryptionKey");
        hashKey = ReadKey(config, "Bank:CardHashKey");
        cvvKey = ReadKey(config, "Bank:CvvKey");
    }

    public byte[] EncryptPan(string pan)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plain = Encoding.UTF8.GetBytes(pan);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(encryptionKey, tag.Length);
        aes.Encrypt(nonce, plain, cipher, tag);

        // Saved together as: nonce + tag + encrypted card number.
        return [.. nonce, .. tag, .. cipher];
    }

    public string HashPan(string pan)
    {
        return Convert.ToHexString(HMACSHA256.HashData(hashKey, Encoding.UTF8.GetBytes(pan)));
    }

    public string CalculateCvv(string pan, int expMonth, int expYear)
    {
        var data = Encoding.UTF8.GetBytes($"{pan}|{expMonth:00}|{expYear}");
        var hash = HMACSHA256.HashData(cvvKey, data);
        var number = BitConverter.ToUInt32(hash, 0) % 1000;
        return number.ToString("000");
    }

    private static byte[] ReadKey(IConfiguration config, string name)
    {
        var value = config[name]
            ?? throw new InvalidOperationException(
                $"{name} is missing. Set it with: dotnet user-secrets set \"{name}\" \"<base64 key>\" --project Bank.Api");
        return Convert.FromBase64String(value);
    }
}
