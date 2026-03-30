using GSTM.IService;
using GSTM.Response;
using System.Net.Mail;

namespace GSTM.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<ApiResponse<bool>> SendOtpEmailAsync(string email, string otpCode, DateTime expiresAt)
        {
            try
            {
                using var client = new SmtpClient(_configuration["Smtp:Host"], int.Parse(_configuration["Smtp:Port"]))
                {
                    EnableSsl = true,
                    UseDefaultCredentials = false,
                    Credentials = new System.Net.NetworkCredential(_configuration["Smtp:Username"], _configuration["Smtp:Password"])
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(_configuration["Smtp:From"], "Group Study App"),
                    Subject = "Mã OTP để đặt lại mật khẩu",
                    Body = $@"<h2>Mã OTP của bạn</h2>
                            <p>Mã OTP để đặt lại mật khẩu của bạn là: <strong>{otpCode}</strong></p>
                            <p>Mã này có hiệu lực đến: {expiresAt:dd/MM/yyyy HH:mm:ss}.</p>
                            <p>Vui lòng không chia sẻ mã này với bất kỳ ai.</p>",
                    IsBodyHtml = true
                };
                mailMessage.To.Add(email);

                await client.SendMailAsync(mailMessage);
                return ApiResponse<bool>.Ok(true);
            }
            catch (SmtpException ex)
            {
                return ApiResponse<bool>.Fail("Không thể gửi email OTP. Vui lòng kiểm tra email và thử lại.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail("Đã xảy ra lỗi khi gửi email. Vui lòng thử lại sau.");
            }
        }
    }
}