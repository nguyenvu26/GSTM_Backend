using System.Security.Cryptography;

namespace GSTM.Utilities
{
    public static class TokenFactory
    {
        public static string CreateRefreshToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }
}