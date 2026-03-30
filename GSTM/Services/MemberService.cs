using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using GSTM.Constants;
using GSTM.Dtos;
using GSTM.IRepository;
using GSTM.IService;
using GSTM.Models;
using GSTM.Requests;
using GSTM.Response;
using GSTM.Utilities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace GSTM.Services
{
    public class MemberService : IMemberService
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly IMemberRepository _memberRepository;
        private readonly IGroupRepository _groupRepository;
        private readonly ITaskRepository _taskRepository;
        private readonly Cloudinary _cloudinary;
        private readonly IOtpCodeRepository _otpCodeRepository;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

        public MemberService(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            IMemberRepository memberRepository,
            IGroupRepository groupRepository,
            ITaskRepository taskRepository,
            Cloudinary cloudinary,
            IOtpCodeRepository otpCodeRepository,
            IConfiguration configuration,
            IEmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _memberRepository = memberRepository;
            _groupRepository = groupRepository;
            _taskRepository = taskRepository;
            _cloudinary = cloudinary;
            _otpCodeRepository = otpCodeRepository;
            _configuration = configuration;
            _emailService = emailService;
        }

        public async Task<ApiResponse<Member>> RegisterAsync(RegisterRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                    return ApiResponse<Member>.Fail(ErrorMessage.InvalidInput);

                var user = new IdentityUser { UserName = request.Email, Email = request.Email };
                var result = await _userManager.CreateAsync(user, request.Password);

                if (!result.Succeeded)
                    return ApiResponse<Member>.Fail(string.Join("; ", result.Errors.Select(e => e.Description)));

                var member = new Member
                {
                    MemberId = user.Id,
                    Name = request.Name,
                    Email = request.Email,
                    NotificationPreferences = "Email",
                    IsActive = false
                };

                await _memberRepository.AddMemberAsync(member);
                return ApiResponse<Member>.Ok(member);
            }
            catch (Exception ex)
            {
                return ApiResponse<Member>.Fail(ex.Message);
            }
        }

        public async Task<Member> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return null;

            var result = await _signInManager.PasswordSignInAsync(request.Email, request.Password, false, false);
            if (!result.Succeeded)
                return null;

            var member = await _memberRepository.GetMemberByEmailAsync(user.Email);
            if (member != null)
            {
                member.IsActive = true;
                await _memberRepository.UpdateMemberAsync(member);
            }
            return member;
        }

        public async Task LogoutAsync(string memberId)
        {
            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member != null)
            {
                member.IsActive = false;
                await _memberRepository.UpdateMemberAsync(member);
            }
        }

        public async Task<ApiResponse<bool>> DeleteMemberAsync(string memberId, string userId)
        {
            if (memberId != userId)
                return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member == null)
                return ApiResponse<bool>.Fail(ErrorMessage.MemberNotFound);

            var hasTasksOrSubtasks = await _memberRepository.HasAssignedTasksOrSubtasksAsync(memberId);
            if (hasTasksOrSubtasks)
                return ApiResponse<bool>.Fail("Không thể xóa thành viên vì họ đang được giao hoặc phê duyệt task/subtask.");

            var user = await _userManager.FindByIdAsync(memberId);
            if (user != null)
            {
                var identityResult = await _userManager.DeleteAsync(user);
                if (!identityResult.Succeeded)
                    return ApiResponse<bool>.Fail(string.Join("; ", identityResult.Errors.Select(e => e.Description)));
            }

            await _memberRepository.DeleteMemberAsync(memberId);
            return ApiResponse<bool>.Ok(true);
        }

        public async Task<MemberDto> GetMemberByIdAsync(string id)
        {
            var member = await _memberRepository.GetMemberByIdAsync(id);
            return member?.ToDto();
        }

        public async Task<List<MemberDto>> SearchMembersByEmailAsync(string email)
        {
            var members = await _memberRepository.SearchMembersByEmailAsync(email);
            return members.Select(m => m.ToDto()).ToList();
        }

        public async Task<ApiResponse<List<GroupSummaryDto>>> GetGroupSummariesForMemberAsync(string memberId)
        {
            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member == null)
                return ApiResponse<List<GroupSummaryDto>>.Fail(ErrorMessage.MemberNotFound);

            var groups = await _groupRepository.GetGroupsByMemberAsync(memberId);

            var result = new List<GroupSummaryDto>();
            foreach (var group in groups)
            {
                var taskCount = await _taskRepository.CountTasksInGroupAsync(group.GroupId, memberId);
                result.Add(new GroupSummaryDto
                {
                    GroupId = group.GroupId,
                    Name = group.Name,
                    TaskCount = taskCount,
                    LeaderId = group.LeaderId
                });
            }

            return ApiResponse<List<GroupSummaryDto>>.Ok(result);
        }

        public async Task<ApiResponse<PagedResult<MemberDto>>> GetGroupMembersAsync(string groupId, string userId, int pageNumber, int pageSize)
        {
            var group = await _groupRepository.GetGroupByIdAsync(groupId);
            if (group == null)
                return ApiResponse<PagedResult<MemberDto>>.Fail(ErrorMessage.GroupNotFound);

            var member = await _memberRepository.GetMemberByEmailAsync(userId);
            if (member == null)
                return ApiResponse<PagedResult<MemberDto>>.Fail(ErrorMessage.Unauthorized);

            if (!await _groupRepository.IsMemberInGroupAsync(groupId, member.MemberId))
                return ApiResponse<PagedResult<MemberDto>>.Fail(ErrorMessage.Unauthorized);

            var members = await _groupRepository.GetGroupMembersAsync(groupId);
            var totalRecords = members.Count;

            var pagedMembers = members
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var memberDtos = pagedMembers.ConvertAll(m => new MemberDto
            {
                MemberId = m.Member.MemberId,
                Name = m.Member.Name,
                Email = m.Member.Email,
                NotificationPreferences = m.Member.NotificationPreferences,
                JoinDate = m.JoinedAt,
                Role = m.Role.ToString(),
                IsActive = m.Member.IsActive
            });

            var pagedResult = new PagedResult<MemberDto>
            {
                Items = memberDtos,
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return ApiResponse<PagedResult<MemberDto>>.Ok(pagedResult);
        }

        public async Task<ApiResponse<MemberDto>> UpdateProfileAsync(string memberId, UpdateProfileRequest request)
        {
            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member == null)
                return ApiResponse<MemberDto>.Fail(ErrorMessage.MemberNotFound);

            member.Name = request.Name;
            member.Email = request.Email;
            member.Description = request.Description;

            var identityUser = await _userManager.FindByIdAsync(memberId);
            if (identityUser != null)
            {
                identityUser.Email = request.Email;
                identityUser.UserName = request.Email;

                var identityResult = await _userManager.UpdateAsync(identityUser);
                if (!identityResult.Succeeded)
                {
                    var errors = string.Join("; ", identityResult.Errors.Select(e => e.Description));
                    return ApiResponse<MemberDto>.Fail(errors);
                }
            }

            await _memberRepository.UpdateMemberAsync(member);

            return ApiResponse<MemberDto>.Ok(member.ToDto());
        }

        public async Task<ApiResponse<MemberDto>> UploadAvatarAsync(string memberId, IFormFile imageFile)
        {
            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member == null)
                return ApiResponse<MemberDto>.Fail(ErrorMessage.MemberNotFound);

            if (imageFile == null || imageFile.Length == 0)
                return ApiResponse<MemberDto>.Fail("Ảnh đại diện là bắt buộc.");

            try
            {
                string? imageUrl = null;
                string? imageHash = null;
                using (var stream = imageFile.OpenReadStream())
                {
                    imageHash = ComputeFileHash(stream);
                    stream.Position = 0;
                    var existingMember = await _memberRepository.GetByImageHashAsync(imageHash);
                    if (existingMember != null)
                    {
                        imageUrl = existingMember.Image;
                    }
                    else
                    {
                        var uploadParams = new ImageUploadParams
                        {
                            File = new FileDescription(imageFile.FileName, stream),
                            Folder = "profile-images"
                        };
                        var uploadResult = await _cloudinary.UploadAsync(uploadParams);
                        if (uploadResult.StatusCode != System.Net.HttpStatusCode.OK)
                        {
                            return ApiResponse<MemberDto>.Fail($"Không thể tải ảnh lên: {uploadResult.Error?.Message}");
                        }
                        imageUrl = uploadResult.SecureUrl.ToString();
                    }
                }

                member.Image = imageUrl;
                member.ImageHash = imageHash;

                await _memberRepository.UpdateMemberAsync(member);
                return ApiResponse<MemberDto>.Ok(member.ToDto());
            }
            catch (Exception ex)
            {
                return ApiResponse<MemberDto>.Fail($"Lỗi khi upload ảnh: {ex.Message}");
            }
        }

        public async Task<ApiResponse<MemberDto>> UpdateProfileWithImageAsync(string memberId, UpdateProfileRequest request, IFormFile? imageFile)
        {
            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member == null)
                return ApiResponse<MemberDto>.Fail(ErrorMessage.MemberNotFound);

            if (imageFile != null && imageFile.Length > 0)
            {
                string? imageUrl = null;
                string? imageHash = null;
                using (var stream = imageFile.OpenReadStream())
                {
                    imageHash = ComputeFileHash(stream);
                    stream.Position = 0;
                    var existingMember = await _memberRepository.GetByImageHashAsync(imageHash);
                    if (existingMember != null)
                    {
                        imageUrl = existingMember.Image;
                    }
                    else
                    {
                        var uploadParams = new ImageUploadParams
                        {
                            File = new FileDescription(imageFile.FileName, stream),
                            Folder = "profile-images"
                        };
                        var uploadResult = await _cloudinary.UploadAsync(uploadParams);
                        if (uploadResult.StatusCode != System.Net.HttpStatusCode.OK)
                        {
                            return ApiResponse<MemberDto>.Fail($"Không thể tải ảnh lên: {uploadResult.Error?.Message}");
                        }
                        imageUrl = uploadResult.SecureUrl.ToString();
                    }
                }
                member.Image = imageUrl;
                member.ImageHash = imageHash;
            }

            member.Name = request.Name;
            member.Email = request.Email;
            member.Description = request.Description;

            var identityUser = await _userManager.FindByIdAsync(memberId);
            if (identityUser != null)
            {
                identityUser.Email = request.Email;
                identityUser.UserName = request.Email;

                var identityResult = await _userManager.UpdateAsync(identityUser);
                if (!identityResult.Succeeded)
                {
                    var errors = string.Join("; ", identityResult.Errors.Select(e => e.Description));
                    return ApiResponse<MemberDto>.Fail(errors);
                }
            }

            await _memberRepository.UpdateMemberAsync(member);
            return ApiResponse<MemberDto>.Ok(member.ToDto());
        }

        private string ComputeFileHash(Stream stream)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(stream);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        public async Task<bool> SetMemberInactiveAsync(string memberId)
        {
            var member = await _memberRepository.GetMemberByEmailAsync(memberId);
            if (member == null)
                return false;

            member.IsActive = false;
            await _memberRepository.UpdateMemberAsync(member);
            return true;
        }

        public async Task<ApiResponse<bool>> RequestOtpAsync(string email)
        {
            try
            {
                if (string.IsNullOrEmpty(email))
                {
                    return ApiResponse<bool>.Fail("Email không được để trống.");
                }

                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                {
                    return ApiResponse<bool>.Fail("Không tìm thấy email.");
                }

                var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                var vietnamNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vietnamTimeZone);

                var recentOtps = await _otpCodeRepository.GetRecentOtpsAsync(email, vietnamNow.AddMinutes(-10));
                if (recentOtps.Count >= 3)
                {
                    return ApiResponse<bool>.Fail("Quá nhiều yêu cầu OTP. Vui lòng thử lại sau 10 phút.");
                }

                await _otpCodeRepository.DeleteOldOtpsAsync(email);

                var otpCode = GenerateOtp();
                var expiresAt = vietnamNow.AddMinutes(10);
                var otp = new OtpCode
                {
                    Email = email,
                    Code = otpCode,
                    CreatedAt = vietnamNow,
                    ExpiresAt = expiresAt,
                    IsUsed = false
                };

                await _otpCodeRepository.CreateOtpCodeAsync(otp);

                var emailResult = await _emailService.SendOtpEmailAsync(email, otpCode, expiresAt);
                if (!emailResult.Success)
                {
                    return ApiResponse<bool>.Fail(emailResult.ErrorMessage);
                }

                return ApiResponse<bool>.Ok(true);
            }
            catch (SmtpException)
            {
                return ApiResponse<bool>.Fail("Không thể gửi email OTP. Vui lòng kiểm tra lại email và thử lại.");
            }
            catch (DbUpdateException)
            {
                return ApiResponse<bool>.Fail("Lỗi hệ thống khi lưu OTP. Vui lòng thử lại sau.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail($"Đã xảy ra lỗi không xác định. Vui lòng thử lại sau.");
            }
        }

        public async Task<ApiResponse<string>> VerifyOtpAsync(string email, string otpCode)
        {
            try
            {
                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(otpCode))
                {
                    return ApiResponse<string>.Fail("Email và mã OTP không được để trống.");
                }

                var otp = await _otpCodeRepository.GetValidOtpCodeAsync(email, otpCode);
                if (otp == null)
                {
                    return ApiResponse<string>.Fail("Mã OTP không hợp lệ hoặc đã hết hạn.");
                }

                await _otpCodeRepository.MarkOtpCodeAsUsedAsync(otp.Id);

                var token = GenerateResetToken(email);
                return ApiResponse<string>.Ok(token);
            }
            catch (DbUpdateException ex)
            {
                return ApiResponse<string>.Fail("Lỗi hệ thống khi xác minh OTP. Vui lòng thử lại sau.");
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Fail("Đã xảy ra lỗi không xác định. Vui lòng thử lại sau.");
            }
        }

        public async Task<ApiResponse<bool>> ResetPasswordAsync(string email, string token, string newPassword)
        {
            try
            {
                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(newPassword))
                {
                    return ApiResponse<bool>.Fail("Email, token và mật khẩu mới không được để trống.");
                }

                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                {
                    return ApiResponse<bool>.Fail("Không tìm thấy email.");
                }

                if (!ValidateResetToken(email, token))
                {
                    return ApiResponse<bool>.Fail("Token không hợp lệ.");
                }

                var resetResult = await _userManager.RemovePasswordAsync(user);
                if (!resetResult.Succeeded)
                {
                    var errors = string.Join(", ", resetResult.Errors.Select(e => e.Description));
                    return ApiResponse<bool>.Fail($"Không thể xóa mật khẩu cũ: {errors}");
                }

                var addPasswordResult = await _userManager.AddPasswordAsync(user, newPassword);
                if (!addPasswordResult.Succeeded)
                {
                    var errors = string.Join(", ", addPasswordResult.Errors.Select(e => e.Description));
                    return ApiResponse<bool>.Fail($"Không thể đặt mật khẩu mới: {errors}");
                }

                var member = await _memberRepository.GetMemberByEmailAsync(email);
                if (member != null)
                {
                    member.IsActive = false;
                    await _memberRepository.UpdateMemberAsync(member);
                }

                return ApiResponse<bool>.Ok(true);
            }
            catch (DbUpdateException ex)
            {
                return ApiResponse<bool>.Fail("Lỗi hệ thống khi cập nhật mật khẩu. Vui lòng thử lại sau.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail("Đã xảy ra lỗi không xác định. Vui lòng thử lại sau.");
            }
        }

        private string GenerateOtp()
        {
            return new Random().Next(100000, 999999).ToString();
        }

        private string GenerateResetToken(string email)
        {
            var claims = new[] { new Claim("email", email) };
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private bool ValidateResetToken(string email, string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true
                }, out var validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;
                return jwtToken.Claims.FirstOrDefault(c => c.Type == "email")?.Value == email;
            }
            catch
            {
                return false;
            }
        }
    }
}