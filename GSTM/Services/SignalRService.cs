using GSTM.Response;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.SignalR.Client;

namespace GSTM.Services
{
    public class SignalRService : IAsyncDisposable
    {
        private readonly NavigationManager _navigationManager;
        private readonly ProtectedLocalStorage _localStorage;
        private HubConnection _hubConnection;
        private bool _isInitialized;

        public SignalRService(NavigationManager navigationManager, ProtectedLocalStorage localStorage)
        {
            _navigationManager = navigationManager;
            _localStorage = localStorage;
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;

            _hubConnection = new HubConnectionBuilder()
                .WithUrl(_navigationManager.ToAbsoluteUri("/chathub"), options =>
                {
                    options.AccessTokenProvider = async () =>
                    {
                        var sessionResult = await _localStorage.GetAsync<LoginResponse>("sessionState");
                        return sessionResult.Success ? sessionResult.Value?.AccessToken : null;
                    };
                })
                .WithAutomaticReconnect()
                .Build();

            try
            {
                await _hubConnection.StartAsync();
                Console.WriteLine("SignalRService: SignalR connection started.");
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SignalRService: SignalR connection failed: {ex.Message}");
            }
        }

        public HubConnection GetHubConnection()
        {
            return _hubConnection;
        }

        public async ValueTask DisposeAsync()
        {
            if (_hubConnection != null)
            {
                if (_hubConnection.State != HubConnectionState.Disconnected)
                {
                    await _hubConnection.StopAsync();
                }
                await _hubConnection.DisposeAsync();
                _hubConnection = null;
                _isInitialized = false;
                Console.WriteLine("SignalRService: SignalR connection disposed.");
            }
        }
    }
}