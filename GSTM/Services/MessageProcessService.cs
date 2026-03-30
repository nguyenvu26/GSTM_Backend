using GSTM.Dtos;
using GSTM.Utilities;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.SignalR.Client;

namespace GSTM.Services
{
    public class MessageProcessService
    {
        private readonly ApiClient _apiClient;
        private readonly SignalRService _signalRService;
        private readonly AuthenticationStateProvider _authStateProvider;
        private List<ConversationSummaryDto> _recentMessages = new();
        public IReadOnlyList<ConversationSummaryDto> RecentMessages => _recentMessages.AsReadOnly();
        public int UnreadConversationsCount { get; private set; }
        public event Action OnChange;
        private string _currentUserId = string.Empty;

        public MessageProcessService(ApiClient apiClient, SignalRService signalRService, AuthenticationStateProvider authStateProvider)
        {
            _apiClient = apiClient;
            _signalRService = signalRService;
            _authStateProvider = authStateProvider;
        }

        public async Task InitializeAsync()
        {
            var authState = await _authStateProvider.GetAuthenticationStateAsync();
            _currentUserId = authState.User.FindFirst("memberId")?.Value ?? string.Empty;

            await LoadRecentMessagesAsync();

            var hubConnection = _signalRService.GetHubConnection();
            if (hubConnection != null)
            {
                hubConnection.On<string, string, string, DateTime, string>("ReceivePrivateMessage", async (senderId, senderName, content, sentAt, image) =>
                {
                    if (senderId != _currentUserId)
                    {
                        var existing = _recentMessages.FirstOrDefault(x => x.PartnerId == senderId);
                        if (existing == null)
                        {
                            var receiver = await _apiClient.GetFromJsonAsync<MemberDto>($"api/member/{senderId}");
                            UpdateRecentMessage(senderId, receiver?.Name ?? senderName, content, sentAt, receiver?.Image ?? image);
                        }
                        else
                        {
                            UpdateRecentMessage(senderId, existing.PartnerName, content, sentAt, existing.PartnerImage);
                        }
                        OnChange?.Invoke();
                    }
                });

                try
                {
                    if (hubConnection.State != HubConnectionState.Connected)
                    {
                        await hubConnection.StartAsync();
                        Console.WriteLine("MessageService: SignalR connection started for receiving messages.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"MessageService: SignalR connection failed: {ex.Message}");
                }
            }
        }

        public async Task LoadRecentMessagesAsync()
        {
            try
            {
                var conversations = await _apiClient.GetFromJsonAsync<List<ConversationSummaryDto>>("api/Message/private/conversations");
                _recentMessages = conversations ?? new List<ConversationSummaryDto>();
                UnreadConversationsCount = _recentMessages.Count(m => m.HasUnread);
                Console.WriteLine($"Loaded recent messages. UnreadConversationsCount: {UnreadConversationsCount}");
                OnChange?.Invoke();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MessageService: Error loading recent messages: {ex.Message}");
                _recentMessages = new List<ConversationSummaryDto>();
                UnreadConversationsCount = 0;
                OnChange?.Invoke();
            }
        }

        public void UpdateRecentMessage(string partnerId, string partnerName, string content, DateTime sentAt, string partnerImage)
        {
            var existing = _recentMessages.FirstOrDefault(x => x.PartnerId == partnerId);
            if (existing != null)
            {
                existing.LastMessageContent = content;
                existing.LastMessageTime = sentAt;
                if (!existing.HasUnread)
                {
                    existing.HasUnread = true;
                    UnreadConversationsCount++;
                    Console.WriteLine($"Updated message for PartnerId: {partnerId}, UnreadConversationsCount: {UnreadConversationsCount}");
                }
            }
            else
            {
                _recentMessages.Add(new ConversationSummaryDto
                {
                    PartnerId = partnerId,
                    PartnerName = partnerName,
                    PartnerImage = partnerImage,
                    LastMessageContent = content,
                    LastMessageTime = sentAt,
                    HasUnread = true
                });
                UnreadConversationsCount++;
                Console.WriteLine($"Added new conversation for PartnerId: {partnerId}, UnreadConversationsCount: {UnreadConversationsCount}");
            }

            _recentMessages = _recentMessages.OrderByDescending(x => x.LastMessageTime).ToList();
            OnChange?.Invoke();
        }

        public async Task AddSentMessage(string receiverId, string receiverName, string content, DateTime sentAt, string receiverImage)
        {
            var existing = _recentMessages.FirstOrDefault(x => x.PartnerId == receiverId);
            if (existing != null)
            {
                if (existing.HasUnread)
                {
                    existing.HasUnread = false;
                    UnreadConversationsCount--; // Giảm UnreadConversationsCount nếu trước đó có tin nhắn chưa đọc
                    Console.WriteLine($"Marked conversation as read for ReceiverId: {receiverId}, UnreadConversationsCount: {UnreadConversationsCount}");
                    try
                    {
                        // Gọi API để đánh dấu tin nhắn là đã đọc
                        await _apiClient.PostAsync<bool, object>($"api/message/private/mark-as-read/{receiverId}", new { });
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error marking messages as read in AddSentMessage: {ex.Message}, StackTrace: {ex.StackTrace}");
                    }
                }
                existing.LastMessageContent = content;
                existing.LastMessageTime = sentAt;
            }
            else
            {
                _recentMessages.Add(new ConversationSummaryDto
                {
                    PartnerId = receiverId,
                    PartnerName = receiverName,
                    PartnerImage = receiverImage,
                    LastMessageContent = content,
                    LastMessageTime = sentAt,
                    HasUnread = false
                });
                Console.WriteLine($"Added new sent message for ReceiverId: {receiverId}, UnreadConversationsCount: {UnreadConversationsCount}");
            }

            _recentMessages = _recentMessages.OrderByDescending(x => x.LastMessageTime).ToList();
            OnChange?.Invoke();

            // Đồng bộ UnreadConversationsCount với server
            await UpdateUnreadCountAsync();
        }

        public async Task UpdateUnreadCountAsync()
        {
            try
            {
                var unreadCount = await _apiClient.GetFromJsonAsync<int>("api/message/private/unread-conversations");
                if (unreadCount != null)
                {
                    UnreadConversationsCount = unreadCount;
                    Console.WriteLine($"Updated UnreadConversationsCount from API: {UnreadConversationsCount}");
                    OnChange?.Invoke();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating unread count: {ex.Message}, StackTrace: {ex.StackTrace}");
            }
        }

        public void MarkConversationAsRead(string partnerId)
        {
            var existing = _recentMessages.FirstOrDefault(x => x.PartnerId == partnerId);
            if (existing != null && existing.HasUnread)
            {
                existing.HasUnread = false;
                UnreadConversationsCount--;
                Console.WriteLine($"Marked conversation as read for PartnerId: {partnerId}, UnreadConversationsCount: {UnreadConversationsCount}");
                OnChange?.Invoke();
            }
        }
    }
}