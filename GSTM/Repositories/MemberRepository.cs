using GSTM.Constants;
using GSTM.Data;
using GSTM.IRepository;
using GSTM.Models;
using GSTM.Utilities;
using Microsoft.EntityFrameworkCore;

namespace GSTM.Repositories
{
    public class MemberRepository : IMemberRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IdGenerator _idGenerator;

        public MemberRepository(ApplicationDbContext context, IdGenerator idGenerator)
        {
            _context = context;
            _idGenerator = idGenerator;
        }

        public async Task<Member> GetMemberByIdAsync(string memberId)
        {
            return await _context.Members.FindAsync(memberId);
        }

        public async Task<Member> GetMemberByUserIdAsync(string userId)
        {
            return await _context.Members.FirstOrDefaultAsync(m => m.MemberId == userId);
        }

        public async Task<Member> GetMemberByEmailAsync(string email)
        {
            return await _context.Members.FirstOrDefaultAsync(m => m.Email == email);
        }

        public async Task<Member> GetByImageHashAsync(string imageHash)
        {
            return await _context.Members.FirstOrDefaultAsync(m => m.ImageHash == imageHash);
        }

        public async Task AddMemberAsync(Member member)
        {
            try
            {
                member.MemberId = await _idGenerator.GenerateIdAsync<Member>(AppConstant.MemberPrefix, "MemberId");
                _context.Members.Add(member);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                throw;
            }
        }

        public async Task DeleteMemberAsync(string memberId)
        {
            var member = await GetMemberByIdAsync(memberId);
            if (member != null)
            {
                _context.Members.Remove(member);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Member>> SearchMembersByEmailAsync(string email)
        {
            var normalizedEmail = email.ToLower();
            return await _context.Members
                .Where(m => m.Email.ToLower().Contains(normalizedEmail))
                .Take(5)
                .ToListAsync();
        }

        public async Task UpdateMemberAsync(Member member)
        {
            _context.Members.Update(member);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> HasAssignedTasksOrSubtasksAsync(string memberId)
        {
            return await _context.Tasks.AnyAsync(t => t.AssignedMemberId == memberId || t.ReviewerId == memberId)
                || await _context.Subtasks.AnyAsync(st => st.AssignedMemberId == memberId || st.ReviewerId == memberId);
        }
    }
}