using Azure.Core;
using GSTM.Data;
using GSTM.Dtos;
using GSTM.IService;
using GSTM.Models;
using GSTM.Requests;
using GSTM.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GSTM.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MemberController : ControllerBase
    {
        private readonly IMemberService _memberService;
        private readonly ITokenService _tokenService;
        private readonly ApplicationDbContext _context;

        public MemberController(IMemberService memberService, ITokenService tokenService, ApplicationDbContext context)
        {
            _memberService = memberService;
            _tokenService = tokenService;
            _context = context;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            try
            {
                var response = await _memberService.RegisterAsync(request);
                return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MemberController: Login error: {ex.Message}, StackTrace: {ex.StackTrace}");
                return StatusCode(500, new { error = $"Server error: {ex.Message}" });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                var user = await _memberService.LoginAsync(request);
                if (user == null)
                {
                    return BadRequest("Tài khoản hoặc mật khẩu không đúng.");
                }

                var accessToken = await _tokenService.GenerateAccessToken(user);
                var refreshToken = await _tokenService.GenerateRefreshToken(user, "BlazorClient");

                return Ok(new LoginResponse { AccessToken = accessToken, RefreshToken = refreshToken });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MemberController: Login error: {ex.Message}, StackTrace: {ex.StackTrace}");
                return StatusCode(500, new { error = $"Server error: {ex.Message}" });
            }
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
        {
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();
            var deviceInfo = userAgent ?? "Unknown";

            var result = await _tokenService.RefreshAccessToken(request.RefreshToken, deviceInfo);

            if (result == null)
            {
                return BadRequest("Invalid refresh token");
            }

            return Ok(new LoginResponse { AccessToken = result.Value.AccessToken, RefreshToken = result.Value.RefreshToken });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            try
            {
                string username = _tokenService.GetUsernameFromToken();

                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized(new { message = "Không xác định được user" });
                }

                var user = await _context.Members.FirstOrDefaultAsync(u => u.Email == username);
                if (user == null)
                {
                    return Unauthorized(new { message = "User không tồn tại" });
                }

                await _tokenService.RevokeAllRefreshTokens(user.MemberId);
                await _memberService.LogoutAsync(user.MemberId);

                return Ok(new { message = "Logged out successfully" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Logout Exception: {ex.Message}");
                return StatusCode(500, new { message = "Lỗi khi đăng xuất" });
            }
        }


        [HttpDelete("{memberId}")]
        [Authorize]
        public async Task<IActionResult> DeleteMember(string memberId)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _memberService.DeleteMemberAsync(memberId, userName);
                return response.Success ? Ok(new { success = true }) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DeleteMember Error: {ex.Message}, StackTrace: {ex.StackTrace}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpGet("search")]
        [Authorize]
        public async Task<IActionResult> SearchMembers([FromQuery] string email)
        {
            var members = await _memberService.SearchMembersByEmailAsync(email);
            return Ok(members);
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<MemberDto>> GetMember(string id)
        {
            var member = await _memberService.GetMemberByIdAsync(id);
            if (member == null) return NotFound();
            return Ok(member);
        }

        [HttpGet("{memberId}/groups")]
        [Authorize]
        public async Task<IActionResult> GetGroupSummariesForMember([FromRoute] string memberId)
        {
            var response = await _memberService.GetGroupSummariesForMemberAsync(memberId);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpPut("{memberId}")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, [FromRoute] string memberId)
        {
            var response = await _memberService.UpdateProfileAsync(memberId, request);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpPost("{memberId}/upload-avatar")]
        [Authorize]
        public async Task<IActionResult> UploadAvatar([FromRoute] string memberId, [FromForm] UploadAvatarRequest request)
        {
            if (request.ImageFile == null || request.ImageFile.Length == 0)
                return BadRequest("Ảnh đại diện là bắt buộc.");

            var response = await _memberService.UploadAvatarAsync(memberId, request.ImageFile);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpPost("set-inactive")]
        public async Task<IActionResult> SetInactive([FromBody] SetInactiveRequest request)
        {
            if (string.IsNullOrEmpty(request.MemberId))
            {
                return BadRequest("MemberId không được để trống.");
            }

            var result = await _memberService.SetMemberInactiveAsync(request.MemberId);
            if (result)
            {
                return Ok(true);
            }
            return NotFound("Không tìm thấy thành viên.");
        }
    }
}