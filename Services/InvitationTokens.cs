using System.Security.Cryptography;
using System.Text;

namespace HRManagementSystem.Services
{
    // Invitation tokens are high-entropy random values, so a fast SHA-256 hash is
    // sufficient here (unlike passwords, which need BCrypt's deliberately slow hash)
    public static class InvitationTokens
    {
        public static string Generate() =>
            Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        public static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        public static bool Matches(string token, string storedHash) =>
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(Hash(token)),
                Encoding.UTF8.GetBytes(storedHash));
    }
}
