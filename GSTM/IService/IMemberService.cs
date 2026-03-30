using GSTM.Dtos;
using GSTM.Models;
using GSTM.Requests;
using GSTM.Response;

namespace GSTM.IService
{
    public interface IMemberService
    {
        Task<ApiResponse<Member>> RegisterAsync(RegisterRequest request);
        Task<Member> LoginAsync(LoginRequest request);
        Task LogoutAsync(string memberId);
        Task<ApiResponse<bool>> DeleteMemberAsync(string memberId, string userId);
        Task<MemberDto> GetMemberByIdAsync(string id);
        Task<List<MemberDto>> SearchMembersByEmailAsync(string email);
        Task<ApiResponse<List<GroupSummaryDto>>> GetGroupSummariesForMemberAsync(string memberId);
        Task<ApiResponse<PagedResult<MemberDto>>> GetGroupMembersAsync(string groupId, string userId, int pageNumber, int pageSize);
        Task<ApiResponse<MemberDto>> UpdateProfileAsync(string memberId, UpdateProfileRequest request);
        Task<ApiResponse<MemberDto>> UpdateProfileWithImageAsync(string memberId, UpdateProfileRequest request, IFormFile? imageFile);
        Task<ApiResponse<MemberDto>> UploadAvatarAsync(string memberId, IFormFile imageFile);
        Task<bool> SetMemberInactiveAsync(string memberId);
        Task<ApiResponse<bool>> RequestOtpAsync(string email);
        Task<ApiResponse<string>> VerifyOtpAsync(string email, string otpCode);
        Task<ApiResponse<bool>> ResetPasswordAsync(string email, string token, string newPassword);
    }
}