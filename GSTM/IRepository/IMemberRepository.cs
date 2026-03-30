using GSTM.Dtos;
using GSTM.Models;
using GSTM.Requests;
using GSTM.Response;

namespace GSTM.IRepository
{
    public interface IMemberRepository
    {
        Task<Member> GetMemberByIdAsync(string memberId);
        Task AddMemberAsync(Member member);
        Task DeleteMemberAsync(string memberId);
        Task<Member> GetMemberByUserIdAsync(string userId);
        Task<Member> GetMemberByEmailAsync(string email);
        Task<List<Member>> SearchMembersByEmailAsync(string email);
        Task UpdateMemberAsync(Member member);
        Task<Member> GetByImageHashAsync(string imageHash);
        Task<bool> HasAssignedTasksOrSubtasksAsync(string memberId);
    }
}