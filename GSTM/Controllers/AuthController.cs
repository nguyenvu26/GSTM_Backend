using GSTM.IService;
using GSTM.Requests;
using GSTM.Response;
using Microsoft.AspNetCore.Mvc;

namespace GSTM.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IMemberService _memberService;

        public AuthController(IMemberService memberService)
        {
            _memberService = memberService;
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            var response = await _memberService.RequestOtpAsync(request.Email);
            return response.Success ? Ok(ApiResponse<bool>.Ok(response.Data)) : BadRequest(ApiResponse<bool>.Fail(response.ErrorMessage));
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            var response = await _memberService.VerifyOtpAsync(request.Email, request.OtpCode);
            return response.Success ? Ok(ApiResponse<string>.Ok(response.Data)) : BadRequest(ApiResponse<string>.Fail(response.ErrorMessage));
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            var response = await _memberService.ResetPasswordAsync(request.Email, request.Token, request.NewPassword);
            return response.Success ? Ok(ApiResponse<bool>.Ok(response.Data)) : BadRequest(ApiResponse<bool>.Fail(response.ErrorMessage));
        }
    }
}