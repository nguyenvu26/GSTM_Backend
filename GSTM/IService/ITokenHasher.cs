namespace GSTM.IService
{
    public interface ITokenHasher
    {
        string Hash(string token);
        bool Verify(string token, string hashed);
    }
}