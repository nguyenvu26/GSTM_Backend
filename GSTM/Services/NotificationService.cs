using GSTM.Models;
using GSTM.Response;
using GSTM.Utilities;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.SignalR.Client;

namespace GSTM.Services
{
    public class NotificationService
    {
        private readonly List<Notification> _notifications = new();
        public IReadOnlyList<Notification> Notifications => _notifications.AsReadOnly();
        public event Action OnChange;
        private readonly ApiClient _apiClient;
        private readonly AuthenticationStateProvider _authStateProvider;
        private readonly SignalRService _signalRService;
        private string _memberId = string.Empty;

        public NotificationService(ApiClient apiClient, AuthenticationStateProvider authStateProvider, SignalRService signalRService)
        {
            _apiClient = apiClient;
            _authStateProvider = authStateProvider;
            _signalRService = signalRService;
        }

        public async Task InitializeAsync()
        {
            await _signalRService.InitializeAsync();

            // Lấy memberId
            var authState = await _authStateProvider.GetAuthenticationStateAsync();
            _memberId = authState.User.FindFirst("memberId")?.Value ?? string.Empty;

            InitializeSignalR();
        }

        private async Task InitializeSignalR()
        {
            int maxRetries = 5;
            int retryDelayMs = 500;
            HubConnection hubConnection = null;

            for (int i = 0; i < maxRetries; i++)
            {
                hubConnection = _signalRService.GetHubConnection();
                if (hubConnection != null && hubConnection.State == HubConnectionState.Connected)
                {
                    break;
                }
                Console.WriteLine($"[NotificationService] HubConnection not ready (attempt {i + 1}/{maxRetries}). Retrying in {retryDelayMs}ms...");
                await Task.Delay(retryDelayMs);
            }

            if (hubConnection == null)
            {
                Console.WriteLine("[NotificationService] HubConnection is null after retries. Ensure SignalRService is initialized.");
                return;
            }

            hubConnection.On<string, string, DateTime>("ReceiveGroupNotification", async (memberId, message, createdAt) =>
            {
                Console.WriteLine($"[NotificationService] Received Group Notification for memberId: {memberId}, message: {message}");
                
                var notification = new Notification
                {
                    Content = message,
                    CreatedAt = createdAt,
                    IsRead = false,
                    MemberId = _memberId
                };
                _notifications.Add(notification);
                NotifyStateChanged();
            });

            hubConnection.On<string>("ReceiveTaskReminder", async (message) =>
            {
                Console.WriteLine($"[NotificationService] Received Task Reminder: {message}");
                var notification = new Notification
                {
                    Content = message,
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false,
                    MemberId = _memberId
                };
                _notifications.Add(notification);
                NotifyStateChanged();
            });

            hubConnection.On<string, string, string?, DateTime>("ReceiveTaskNotification", async (message, taskId, subtaskId, createdAt) =>
            {
                Console.WriteLine($"[NotificationService] Received Task Notification: {message}, taskId: {taskId}, subtaskId: {subtaskId}");
                var notification = new Notification
                {
                    Content = message,
                    CreatedAt = createdAt,
                    IsRead = false,
                    MemberId = _memberId
                };
                _notifications.Add(notification);
                NotifyStateChanged();
            });

            hubConnection.Closed += async (ex) =>
            {
                Console.WriteLine($"[NotificationService] SignalR connection closed: {ex?.Message}");
                await Task.CompletedTask;
            };

            hubConnection.Reconnecting += async (ex) =>
            {
                Console.WriteLine($"[NotificationService] SignalR reconnecting: {ex?.Message}");
                await Task.CompletedTask;
            };

            hubConnection.Reconnected += async (connectionId) =>
            {
                Console.WriteLine($"[NotificationService] SignalR reconnected with connectionId: {connectionId}");
                await LoadNotificationsAsync();
                await Task.CompletedTask;
            };
        }

        private async Task AddNotificationToServerAsync(Notification notification)
        {
            try
            {
                var response = await _apiClient.PostAsync<ApiResponse<Notification>, Notification>("api/notification", notification);
                if (response.Success)
                {
                    var existingNotification = _notifications.FirstOrDefault(n => n.Content == notification.Content && n.CreatedAt == notification.CreatedAt);
                    if (existingNotification != null)
                    {
                        existingNotification.NotificationId = response.Data.NotificationId;
                    }
                    NotifyStateChanged();
                }
                else
                {
                    Console.WriteLine($"[NotificationService] Failed to add notification: {response.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NotificationService] Error adding notification to server: {ex.Message}");
            }
        }

        public async Task LoadNotificationsAsync(bool? isRead = null)
        {
            try
            {
                if (string.IsNullOrEmpty(_memberId))
                {
                    var authState = await _authStateProvider.GetAuthenticationStateAsync();
                    _memberId = authState.User.FindFirst("memberId")?.Value ?? string.Empty;
                }

                var query = isRead.HasValue ? $"?isRead={isRead.Value}" : "";
                var response = await _apiClient.GetFromJsonAsync<ApiResponse<List<Notification>>>($"api/notification/{_memberId}{query}");
                if (response != null && response.Success)
                {
                    _notifications.Clear();
                    _notifications.AddRange(response.Data);
                    NotifyStateChanged();
                }
                else
                {
                    Console.WriteLine($"[NotificationService] Failed to load notifications: {response?.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NotificationService] Error loading notifications: {ex.Message}");
            }
        }

        public void AddNotification(Notification notification)
        {
            _notifications.Add(notification);
            NotifyStateChanged();
        }

        public async Task AddNotificationAsync(string message)
        {
            if (string.IsNullOrEmpty(_memberId))
            {
                var authState = await _authStateProvider.GetAuthenticationStateAsync();
                _memberId = authState.User.FindFirst("memberId")?.Value ?? string.Empty;
            }

            var notification = new Notification
            {
                Content = message,
                CreatedAt = DateTime.UtcNow,
                IsRead = false,
                MemberId = _memberId
            };
            await AddNotificationToServerAsync(notification);
        }

        public async Task MarkAllNotificationsAsReadAsync()
        {
            try
            {
                var response = await _apiClient.PostAsync<ApiResponse<bool>, object>($"api/notification/mark-all-read", new { MemberId = _memberId });
                if (response.Success)
                {
                    foreach (var notification in _notifications)
                    {
                        notification.IsRead = true;
                    }
                    NotifyStateChanged();
                }
                else
                {
                    Console.WriteLine($"[NotificationService] Failed to mark all notifications as read: {response.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NotificationService] Error marking all notifications as read: {ex.Message}");
            }
        }

        public void Clear()
        {
            _notifications.Clear();
            NotifyStateChanged();
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
}