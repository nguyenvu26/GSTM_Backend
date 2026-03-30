using GSTM.Models;

namespace GSTM.IRepository
{
    public interface INotificationRepository
    {
        Task AddNotificationAsync(Notification notification);
        Task<List<Notification>> GetNotificationsByMemberAsync(string memberId, bool? isRead = null);
        Task UpdateNotificationAsync(Notification notification);
        Task MarkAllNotificationsAsReadAsync(string memberId);
    }
}