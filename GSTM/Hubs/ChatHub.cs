using GSTM.IRepository;
using GSTM.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace GSTM.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly IGroupRepository _groupRepository;
        private readonly ApiClient _apiClient;
        private static readonly ConcurrentDictionary<string, string> _userConnections = new ConcurrentDictionary<string, string>();

        public ChatHub(IGroupRepository groupRepository, ApiClient apiClient)
        {
            _groupRepository = groupRepository;
            _apiClient = apiClient;
        }

        public async Task SendGroupMessage(string groupId, string senderId, string senderName, string content)
        {
            await Clients.Group(groupId).SendAsync("ReceiveGroupMessage", senderId, senderName, content, DateTime.Now);
        }

        public async Task SendPrivateMessage(string receiverId, string senderId, string senderName, string content, DateTime sentAt, string image)
        {
            await Clients.Users(new[] { receiverId, senderId }).SendAsync("ReceivePrivateMessage", senderId, senderName, content, sentAt, image);
        }

        public async Task JoinGroup(string groupId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, groupId);
        }

        public async Task LeaveGroup(string groupId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupId);
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.Identity?.Name ?? Context.User?.Claims.FirstOrDefault(c => c.Type == "email")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                // Xóa kết nối cũ nếu tồn tại
                if (_userConnections.TryRemove(userId, out var oldConnectionId))
                {
                    await Groups.RemoveFromGroupAsync(oldConnectionId, userId);
                    Console.WriteLine($"[ChatHub] Removed old ConnectionId: {oldConnectionId} for user {userId}, Time: {DateTime.Now}");
                }

                _userConnections.TryAdd(userId, Context.ConnectionId);
                Console.WriteLine($"[ChatHub] User {userId} connected with ConnectionId: {Context.ConnectionId}, Time: {DateTime.Now}");
            }
            await Clients.Caller.SendAsync("ConnectionId", Context.ConnectionId);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var userId = Context.User?.Identity?.Name ?? Context.User?.Claims.FirstOrDefault(c => c.Type == "email")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                if (_userConnections.TryRemove(userId, out var connectionId))
                {
                    Console.WriteLine($"[ChatHub] User {userId} disconnected, ConnectionId: {connectionId}, Reason: {exception?.Message ?? "Unknown"}, Time: {DateTime.Now}");
                    await SetUserInactive(userId);
                }
            }
            await base.OnDisconnectedAsync(exception);
        }

        private async Task SetUserInactive(string memberId)
        {
            try
            {
                var result = await _apiClient.SetMemberInactiveAsync(memberId);
                if (result)
                {
                    Console.WriteLine($"[ChatHub] Set IsActive = false for user {memberId}, Time: {DateTime.Now}");
                }
                else
                {
                    Console.WriteLine($"[ChatHub] Failed to set IsActive = false for user {memberId}: Member not found, Time: {DateTime.Now}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChatHub] Error setting IsActive = false for user {memberId}: {ex.Message}, Time: {DateTime.Now}");
            }
        }

        public async Task Logout(string userId)
        {
            if (!string.IsNullOrEmpty(userId))
            {
                if (_userConnections.TryRemove(userId, out var connectionId))
                {
                    await Groups.RemoveFromGroupAsync(connectionId, userId);
                    Console.WriteLine($"[ChatHub] User {userId} logged out, removed ConnectionId: {connectionId}, Time: {DateTime.Now}");
                    await SetUserInactive(userId);
                }
            }
        }

        // Notify when receive new task
        public async Task SendTaskReminder(string userId, string message)
        {
            Console.WriteLine($"[{DateTime.Now}] ChatHub: Sending ReceiveTaskReminder to userId: {userId}, Message: {message}");
            await Clients.User(userId).SendAsync("ReceiveTaskReminder", message);
        }

        // Notify when new user join group
        public async Task NotifyUserJoinedGroup(string groupId, string userId, string userName)
        {
            var message = $"{userName} has joined the group.";
            await Clients.Group(groupId).SendAsync("ReceiveGroupNotification", userId, message, DateTime.Now);
        }

        // Notify when having user leave group
        public async Task NotifyUserLeftGroup(string groupId, string userId, string userName)
        {
            var message = $"{userName} has left the group.";
            await Clients.Group(groupId).SendAsync("ReceiveGroupNotification", userId, message, DateTime.Now);
        }
    }
}