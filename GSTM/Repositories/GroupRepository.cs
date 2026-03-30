using GSTM.Constants;
using GSTM.Data;
using GSTM.IRepository;
using GSTM.Models;
using GSTM.Utilities;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace GSTM.Repository
{
    public class GroupRepository : IGroupRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IdGenerator _idGenerator;

        public GroupRepository(ApplicationDbContext context, IdGenerator idGenerator)
        {
            _context = context;
            _idGenerator = idGenerator;
        }

        public async Task<Group> GetGroupByLinkAsync(string link)
        {
            return await _context.Groups
                .Include(g => g.Leader)
                .Include(g => g.GroupMembers)
                .FirstOrDefaultAsync(g => g.Link == link);
        }

        public async Task<Group> GetGroupByIdAsync(string groupId)
        {
            return await _context.Groups
                .Include(g => g.Leader)
                .Include(g => g.GroupMembers).ThenInclude(gm => gm.Member)
                .FirstOrDefaultAsync(g => g.GroupId == groupId);
        }

        public async Task AddGroupAsync(Group group)
        {
            group.GroupId = _idGenerator.GenerateId<Group>(AppConstant.GroupPrefix);
            _context.Groups.Add(group);
            await _context.SaveChangesAsync();
        }

        public async Task AddGroupMemberAsync(GroupMember groupMember)
        {
            groupMember.GroupMemberId = await _idGenerator.GenerateIdAsync<GroupMember>(AppConstant.GroupMemberPrefix, "GroupMemberId");
            _context.GroupMembers.Add(groupMember);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteGroupAsync(string groupId)
        {
            var group = await GetGroupByIdAsync(groupId);
            if (group != null)
            {
                _context.Groups.Remove(group);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> IsMemberInGroupAsync(string groupId, string memberId)
        {
            return await _context.GroupMembers
                .AnyAsync(gm => gm.GroupId == groupId && gm.MemberId == memberId);
        }

        public async Task<bool> IsLeaderAsync(string groupId, string memberId)
        {
            var group = await _context.Groups
                .Include(g => g.GroupMembers)
                .FirstOrDefaultAsync(g => g.GroupId == groupId);
            return group != null && group.LeaderId == memberId;
        }

        public async Task<List<GroupMember>> GetGroupMembersAsync(string groupId)
        {
            return await _context.GroupMembers
                .Where(gm => gm.GroupId == groupId)
                .Include(gm => gm.Member)
                .ToListAsync();
        }

        public async Task<List<Group>> GetGroupsByMemberAsync(string memberId)
        {
            return await _context.GroupMembers
                .Where(gm => gm.MemberId == memberId)
                .Include(gm => gm.Group)
                .ThenInclude(g => g.Leader)
                .Include(gm => gm.Group)
                .ThenInclude(g => g.GroupMembers)
                .Select(gm => gm.Group)
                .ToListAsync();
        }

        public async Task RemoveMemberFromGroupAsync(string groupId, string memberId)
        {
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.MemberId == memberId);

            if (member != null)
            {
                _context.GroupMembers.Remove(member);
                await _context.SaveChangesAsync();
            }
        }

        public async Task UpdateGroupAsync(Group group)
        {
            _context.Groups.Update(group);
            await _context.SaveChangesAsync();
        }
    }
}