using GSTM.Data;
using GSTM.IRepository;
using GSTM.Models;
using Microsoft.EntityFrameworkCore;

namespace GSTM.Repositories
{
    public class OtpCodeRepository : IOtpCodeRepository
    {
        private readonly ApplicationDbContext _context;

        public OtpCodeRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task CreateOtpCodeAsync(OtpCode otpCode)
        {
            _context.OtpCodes.Add(otpCode);
            await _context.SaveChangesAsync();
        }

        public async Task<OtpCode> GetValidOtpCodeAsync(string email, string code)
        {
            var otp = await _context.OtpCodes
                .FirstOrDefaultAsync(o => o.Email == email && o.Code == code && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow);
            return otp;
        }

        public async Task MarkOtpCodeAsUsedAsync(int id)
        {
            var otp = await _context.OtpCodes.FindAsync(id);
            if (otp != null)
            {
                otp.IsUsed = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<OtpCode>> GetRecentOtpsAsync(string email, DateTime since)
        {
            return await _context.OtpCodes
                .Where(o => o.Email == email && o.CreatedAt >= since)
                .ToListAsync();
        }

        public async Task DeleteOldOtpsAsync(string email)
        {
            var oldOtps = await _context.OtpCodes
                .Where(o => o.Email == email)
                .ToListAsync();
            _context.OtpCodes.RemoveRange(oldOtps);
            await _context.SaveChangesAsync();
        }
    }
}