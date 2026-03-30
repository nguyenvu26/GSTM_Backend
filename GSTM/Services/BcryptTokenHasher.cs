using GSTM.IService;

namespace GSTM.Services
{
    public class BcryptTokenHasher : ITokenHasher
    {
        public string Hash(string token) => BCrypt.Net.BCrypt.HashPassword(token);
        public bool Verify(string token, string hashed) => BCrypt.Net.BCrypt.Verify(token, hashed);
    }
}