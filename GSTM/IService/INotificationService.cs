using GSTM.Models;
using GSTM.Response;

namespace GSTM.IService
{
    public interface INotificationService
    {
        Task AddNotificationAsync(string memberId, string content);
        Task<ApiResponse<List<Notification>>> GetNotificationsByMemberAsync(string memberId, bool? isRead);
        Task<ApiResponse<bool>> MarkNotificationAsReadAsync(string notificationId, string memberId);
        Task<ApiResponse<bool>> MarkAllNotificationsAsReadAsync(string memberId);
    }
}