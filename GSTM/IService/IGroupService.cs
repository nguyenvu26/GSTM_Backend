using GSTM.Dtos;
using GSTM.Requests;
using GSTM.Response;

namespace GSTM.IService
{
    public interface IGroupService
    {
        Task<ApiResponse<GroupDto>> CreateGroupAsync(GroupRequest request, string userId);
        Task<ApiResponse<bool>> AddMemberToGroupAsync(string groupId, AddMemberToGroupRequest request, string userId);
        Task<ApiResponse<bool>> DeleteGroupAsync(string groupId, string userId);
        Task<ApiResponse<List<MemberDto>>> GetGroupMembersAsync(string groupId, string userId);
        Task<ApiResponse<PagedResult<MemberDto>>> GetGroupMembersAsync(string groupId, string userId, int pageNumber, int pageSize);
        Task<ApiResponse<List<GroupDto>>> GetGroupsByMemberAsync(string memberId);
        Task<ApiResponse<bool>> RemoveMemberFromGroupAsync(string groupId, string memberIdToRemove, string currentUserId);
        Task<ApiResponse<GroupDto>> UpdateGroupAsync(string groupId, GroupRequest request, string userId);
        Task<ApiResponse<PagedResult<GroupDto>>> GetGroupsByMemberAsync(string memberId, int pageNumber, int pageSize);
        Task<ApiResponse<bool>> JoinByLinkAsync(string link, string userId);
        Task<ApiResponse<GroupDto>> GetGroupByIdAsync(string groupId, string userId);
    }
}