using GSTM.Requests;
using GSTM.Response;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Localization;
using Newtonsoft.Json;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Net.Http.Headers;

namespace GSTM.Utilities
{
    public class ApiClient
    {
        private readonly HttpClient httpClient;
        private readonly ProtectedLocalStorage localStorage;
        private readonly NavigationManager navigationManager;
        private readonly AuthenticationStateProvider authStateProvider;
        private readonly IConfiguration configuration;

        public ApiClient(HttpClient httpClient,
                         ProtectedLocalStorage localStorage,
                         NavigationManager navigationManager,
                         AuthenticationStateProvider authStateProvider,
                         IConfiguration configuration)
        {
            this.httpClient = httpClient;
            this.localStorage = localStorage;
            this.navigationManager = navigationManager;
            this.authStateProvider = authStateProvider;
            this.configuration = configuration;
        }

        public async Task SetAuthorizeHeader()
        {
            try
            {
                var sessionState = (await localStorage.GetAsync<LoginResponse>("sessionState")).Value;

                if (sessionState == null || string.IsNullOrWhiteSpace(sessionState.AccessToken))
                {
                    await LogoutAndRedirect();
                    return;
                }

                var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var tokenExpiry = GetTokenExpiryTime(sessionState.AccessToken ?? null);

                if (tokenExpiry <= now + 60)
                {
                    var refreshed = await TryRefreshToken(sessionState.RefreshToken);
                    if (!refreshed)
                    {
                        await LogoutAndRedirect();
                        return;
                    }

                    sessionState = (await localStorage.GetAsync<LoginResponse>("sessionState")).Value;
                }

                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessionState.AccessToken);

                var requestCulture = new RequestCulture(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
                var cultureCookieValue = CookieRequestCultureProvider.MakeCookieValue(requestCulture);
                httpClient.DefaultRequestHeaders.Add("Cookie", $"{CookieRequestCultureProvider.DefaultCookieName}={cultureCookieValue}");
            }
            catch (Exception)
            {
                await LogoutAndRedirect();
            }
        }

        private async Task<bool> TryRefreshToken(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return false;

            var requestBody = new RefreshTokenRequest
            {
                RefreshToken = refreshToken
            };

            var response = await httpClient.PostAsJsonAsync($"{configuration["Smtp:Host"]}/api/member/refresh", requestBody);

            if (!response.IsSuccessStatusCode)
                return false;

            var newSession = await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (newSession == null) return false;

            await ((CustomAuthStateProvider)authStateProvider).MarkUserAsAuthenticated(newSession);
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newSession.AccessToken);
            return true;
        }

        private async Task LogoutAndRedirect()
        {
            await ((CustomAuthStateProvider)authStateProvider).MarkUserAsLoggedOut();
            navigationManager.NavigateTo("/login", forceLoad: true);
        }

        public static long GetTokenExpiryTime(string jwtToken)
        {
            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(jwtToken);
            var exp = token.Payload.Exp;

            return exp ?? 0;
        }

        public async Task<T> GetFromJsonAsync<T>(string path)
        {
            await SetAuthorizeHeader();

            var response = await httpClient.GetAsync(path);
            var content = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    var result = JsonConvert.DeserializeObject<T>(content);
                    if (EqualityComparer<T>.Default.Equals(result, default(T)))
                    {
                        return default(T);
                    }

                    return result;
                }
                catch (JsonException ex)
                {
                    throw new ApplicationException("Lỗi khi phân tích dữ liệu JSON: " + ex.Message);
                }
                catch (ApplicationException ex)
                {
                    Console.WriteLine("API Error: " + ex.Message);
                    throw;
                }
            }
            else
            {
                throw new ApplicationException(content);
            }
        }

        public async Task<T1> PostAsync<T1, T2>(string path, T2 postModel)
        {
            await SetAuthorizeHeader();

            HttpResponseMessage res;
            if (postModel is MultipartFormDataContent formData)
            {
                res = await httpClient.PostAsync(path, formData);
            }
            else
            {
                res = await httpClient.PostAsJsonAsync(path, postModel);
            }

            var content = await res.Content.ReadAsStringAsync();

            if (res.IsSuccessStatusCode)
            {
                try
                {
                    var result = JsonConvert.DeserializeObject<T1>(content);
                    if (result == null)
                        throw new ApplicationException("Không thể phân tích nội dung trả về từ server.");
                    return result;
                }
                catch (JsonException ex)
                {
                    throw new ApplicationException("Lỗi khi phân tích dữ liệu JSON: " + ex.Message);
                }
            }
            else
            {
                try
                {
                    var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(content);
                    if (errorResponse?.Errors != null)
                    {
                        var errorMessages = string.Join("; ", errorResponse.Errors.SelectMany(e => e.Value));
                        throw new ApplicationException(errorMessages);
                    }
                    throw new ApplicationException(content);
                }
                catch (JsonException)
                {
                    throw new ApplicationException(content);
                }
            }
        }

        public async Task PostAsync(string path)
        {
            await SetAuthorizeHeader();

            var res = await httpClient.PostAsync(path, null);
            var content = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
            {
                throw new ApplicationException(content);
            }
        }

        public async Task<T1> PostWithoutAuthAsync<T1, T2>(string path, T2 postModel)
        {
            var res = await httpClient.PostAsJsonAsync(path, postModel);
            var content = await res.Content.ReadAsStringAsync();

            if (res.IsSuccessStatusCode)
            {
                return JsonConvert.DeserializeObject<T1>(content);
            }
            else
            {
                throw new ApplicationException(content);
            }
        }

        public async Task<T1> PutAsync<T1, T2>(string path, T2 postModel)
        {
            await SetAuthorizeHeader();
            var res = await httpClient.PutAsJsonAsync(path, postModel);
            var content = await res.Content.ReadAsStringAsync();
            if (res != null && res.IsSuccessStatusCode)
            {
                return JsonConvert.DeserializeObject<T1>(content);
            }
            else
            {
                throw new ApplicationException(content);
            }
        }

        public async Task<T> DeleteAsync<T>(string path)
        {
            await SetAuthorizeHeader();
            return await httpClient.DeleteFromJsonAsync<T>(path);
        }

        public async Task<bool> SetMemberInactiveAsync(string memberId)
        {
            await SetAuthorizeHeader();
            var request = new SetInactiveRequest { MemberId = memberId };
            var response = await httpClient.PostAsJsonAsync("api/member/set-inactive", request);
            var content = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    return JsonConvert.DeserializeObject<bool>(content);
                }
                catch (JsonException ex)
                {
                    throw new ApplicationException("Lỗi khi phân tích dữ liệu JSON: " + ex.Message);
                }
            }
            else
            {
                try
                {
                    var errorResponse = JsonConvert.DeserializeObject<ErrorResponse>(content);
                    if (errorResponse?.Errors != null)
                    {
                        var errorMessages = string.Join("; ", errorResponse.Errors.SelectMany(e => e.Value));
                        throw new ApplicationException(errorMessages);
                    }
                    throw new ApplicationException(content);
                }
                catch (JsonException)
                {
                    throw new ApplicationException(content);
                }
            }
        }
    }
}