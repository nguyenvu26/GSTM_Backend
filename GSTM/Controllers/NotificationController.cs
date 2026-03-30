using GSTM.IService;
using GSTM.Models;
using GSTM.Response;
using Microsoft.AspNetCore.Mvc;

namespace GSTM.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("{memberId}")]
        public async Task<ActionResult<ApiResponse<List<Notification>>>> GetNotifications(string memberId, [FromQuery] bool? isRead)
        {
            var response = await _notificationService.GetNotificationsByMemberAsync(memberId, isRead);
            if (response.Success)
                return Ok(response);
            return BadRequest(response);
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<Notification>>> AddNotification([FromBody] Notification notification)
        {
            try
            {
                await _notificationService.AddNotificationAsync(notification.MemberId, notification.Content);
                var response = await _notificationService.GetNotificationsByMemberAsync(notification.MemberId, isRead: false);
                var savedNotification = response.Success
                    ? response.Data.FirstOrDefault(n => n.Content == notification.Content && n.CreatedAt == notification.CreatedAt)
                    : null;
                if (savedNotification == null)
                    return BadRequest(ApiResponse<Notification>.Fail("Failed to retrieve saved notification"));
                return Ok(ApiResponse<Notification>.Ok(savedNotification));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NotificationController] Error adding notification: {ex.Message}");
                return BadRequest(ApiResponse<Notification>.Fail("Failed to add notification"));
            }
        }

        [HttpPost("{notificationId}/mark-read")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkNotificationAsRead(string notificationId, [FromBody] object request)
        {
            var memberId = User.FindFirst("memberId")?.Value;
            var response = await _notificationService.MarkNotificationAsReadAsync(notificationId, memberId);
            if (response.Success)
                return Ok(response);
            return BadRequest(response);
        }

        [HttpPost("mark-all-read")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkAllNotificationsAsRead([FromBody] object request)
        {
            var memberId = User.FindFirst("memberId")?.Value; // request.ToStringValue("MemberId");
            var response = await _notificationService.MarkAllNotificationsAsReadAsync(memberId);
            if (response.Success)
                return Ok(response);
            return BadRequest(response);
        }
    }

    public static class ObjectExtensions
    {
        public static string ToStringValue(this object obj, string propertyName)
        {
            var property = obj.GetType().GetProperty(propertyName);
            return property?.GetValue(obj)?.ToString();
        }
    }
}