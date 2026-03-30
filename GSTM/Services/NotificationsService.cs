using GSTM.Constants;
using GSTM.IRepository;
using GSTM.IService;
using GSTM.Models;
using GSTM.Response;

namespace GSTM.Services
{
    public class NotificationsService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationsService(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        public async Task AddNotificationAsync(string memberId, string content)
        {
            var notification = new Notification
            {
                MemberId = memberId,
                Content = content,
                IsRead = false
            };
            await _notificationRepository.AddNotificationAsync(notification);
            Console.WriteLine($"[NotificationsService] Added notification for MemberId: {memberId}, Content: {content}");
        }

        public async Task<ApiResponse<List<Notification>>> GetNotificationsByMemberAsync(string memberId, bool? isRead)
        {
            try
            {
                var notifications = await _notificationRepository.GetNotificationsByMemberAsync(memberId, isRead);
                return ApiResponse<List<Notification>>.Ok(notifications);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NotificationsService] Error getting notifications for MemberId: {memberId}, Error: {ex.Message}");
                return ApiResponse<List<Notification>>.Fail("Đã xảy ra lỗi khi lấy danh sách thông báo");
            }
        }

        public async Task<ApiResponse<bool>> MarkNotificationAsReadAsync(string notificationId, string memberId)
        {
            try
            {
                var notification = (await _notificationRepository.GetNotificationsByMemberAsync(memberId))
                    .FirstOrDefault(n => n.NotificationId == notificationId);
                if (notification == null)
                    return ApiResponse<bool>.Fail("Thông báo không tồn tại hoặc không thuộc về người dùng");

                notification.IsRead = true;
                await _notificationRepository.UpdateNotificationAsync(notification);
                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NotificationsService] Error marking notification as read, NotificationId: {notificationId}, Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Đã xảy ra lỗi khi đánh dấu thông báo là đã đọc");
            }
        }

        public async Task<ApiResponse<bool>> MarkAllNotificationsAsReadAsync(string memberId)
        {
            try
            {
                await _notificationRepository.MarkAllNotificationsAsReadAsync(memberId);
                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NotificationsService] Error marking all notifications as read for MemberId: {memberId}, Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Đã xảy ra lỗi khi đánh dấu tất cả thông báo là đã đọc");
            }
        }
    }
}