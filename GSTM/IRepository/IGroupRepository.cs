using GSTM.Models;

namespace GSTM.IRepository
{
    public interface IGroupRepository
    {
        Task<Group> GetGroupByIdAsync(string groupId);
        Task AddGroupAsync(Group group);
        Task AddGroupMemberAsync(GroupMember groupMember);
        Task<bool> IsMemberInGroupAsync(string groupId, string memberId);
        Task<bool> IsLeaderAsync(string groupId, string memberId);
        Task<List<GroupMember>> GetGroupMembersAsync(string groupId);
        Task DeleteGroupAsync(string groupId);
        Task<List<Group>> GetGroupsByMemberAsync(string memberId);
        Task RemoveMemberFromGroupAsync(string groupId, string memberId);
        Task UpdateGroupAsync(Group group);
        Task<Group> GetGroupByLinkAsync(string link);
    }
}