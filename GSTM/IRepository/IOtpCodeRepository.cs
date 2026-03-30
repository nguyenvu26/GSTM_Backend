using GSTM.Models;

namespace GSTM.IRepository
{
    public interface IOtpCodeRepository
    {
        Task CreateOtpCodeAsync(OtpCode otpCode);
        Task<OtpCode> GetValidOtpCodeAsync(string email, string code);
        Task MarkOtpCodeAsUsedAsync(int id);
        Task<List<OtpCode>> GetRecentOtpsAsync(string email, DateTime since);
        Task DeleteOldOtpsAsync(string email);
    }
}