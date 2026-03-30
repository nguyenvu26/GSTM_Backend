using GSTM.Constants;
using GSTM.Data;
using GSTM.IRepository;
using GSTM.Models;
using GSTM.Utilities;
using Microsoft.EntityFrameworkCore;
using System;

namespace GSTM.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IdGenerator _idGenerator;

        public NotificationRepository(ApplicationDbContext context, IdGenerator idGenerator)
        {
            _context = context;
            _idGenerator = idGenerator;
        }

        public async Task AddNotificationAsync(Notification notification)
        {
            notification.NotificationId = await _idGenerator.GenerateIdAsync<Notification>(AppConstant.NotificationPrefix, "NotificationId");
            TimeZoneInfo vnTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            notification.CreatedAt = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vnTimeZone);
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Notification>> GetNotificationsByMemberAsync(string memberId, bool? isRead = null)
        {
            var query = _context.Notifications
                .Where(n => n.MemberId == memberId);

            if (isRead.HasValue)
            {
                query = query.Where(n => n.IsRead == isRead.Value);
            }

            return await query
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task UpdateNotificationAsync(Notification notification)
        {
            _context.Notifications.Update(notification);
            await _context.SaveChangesAsync();
        }

        public async Task MarkAllNotificationsAsReadAsync(string memberId)
        {
            var notifications = await _context.Notifications
                .Where(n => n.MemberId == memberId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();
        }
    }
}