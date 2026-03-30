using GSTM.Response;

namespace GSTM.IService
{
    public interface IEmailService
    {
        Task<ApiResponse<bool>> SendOtpEmailAsync(string email, string otpCode, DateTime expiresAt);
    }
}