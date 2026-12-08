using System.Security.Cryptography;
using System.Text;

namespace DocForce.Share;

public static class Helpers
{
    public static (string token, string tokenHash) GenerateSHA256Hash()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return (token, Hash(token));
    }

    public static string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
