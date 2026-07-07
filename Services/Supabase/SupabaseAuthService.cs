using System;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AllesApp.Services.Supabase
{
    public class SupabaseAuthService
    {
        private readonly SupabaseClient _client;

        private const string AccessTokenKey = "supabase_access_token";
        private const string RefreshTokenKey = "supabase_refresh_token";

        public SupabaseAuthService(SupabaseClient client)
        {
            _client = client;
        }

        public record SignInRequest(
            [property: JsonPropertyName("email")] string Email,
            [property: JsonPropertyName("password")] string Password);

        public record AuthResponse(
            [property: JsonPropertyName("access_token")] string AccessToken,
            [property: JsonPropertyName("refresh_token")] string RefreshToken,
            [property: JsonPropertyName("expires_in")] int ExpiresIn);

        public async Task InitializeAsync()
        {
            try
            {
                var session = await GetStoredSessionAsync();
                if (session != null && !string.IsNullOrWhiteSpace(session.Value.AccessToken))
                {
                    _client.SetAuthToken(session.Value.AccessToken);
                }
            }
            catch
            {
                // ignore if secure storage is unavailable
            }
        }

        public async Task<string?> GetAccessTokenAsync()
        {
            try
            {
                var session = await GetStoredSessionAsync();
                return session?.AccessToken;
            }
            catch
            {
                return null;
            }
        }

        public async Task<(string AccessToken, string RefreshToken)?> GetStoredSessionAsync()
        {
            try
            {
                var accessToken = await Microsoft.Maui.Storage.SecureStorage.GetAsync(AccessTokenKey);
                var refreshToken = await Microsoft.Maui.Storage.SecureStorage.GetAsync(RefreshTokenKey);

                if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(refreshToken))
                    return null;

                return (accessToken, refreshToken);
            }
            catch
            {
                return null;
            }
        }

        private async Task StoreSessionAsync(AuthResponse auth)
        {
            _client.SetAuthToken(auth.AccessToken);

            try
            {
                await Microsoft.Maui.Storage.SecureStorage.SetAsync(AccessTokenKey, auth.AccessToken);
                await Microsoft.Maui.Storage.SecureStorage.SetAsync(RefreshTokenKey, auth.RefreshToken);
            }
            catch
            {
            }
        }

        public async Task<AuthResponse?> SignInAsync(string email, string password)
        {
            var resp = await _client.Http.PostAsJsonAsync("/auth/v1/token?grant_type=password", new { email, password });
            if (!resp.IsSuccessStatusCode) return null;

            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null)
            {
                await StoreSessionAsync(auth);
            }

            return auth;
        }

        public async Task<AuthResponse?> SignUpAsync(string email, string password)
        {
            var resp = await _client.Http.PostAsJsonAsync("/auth/v1/signup", new { email, password });
            if (!resp.IsSuccessStatusCode) return null;

            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null)
            {
                await StoreSessionAsync(auth);
            }

            return auth;
        }

        public async Task<AuthResponse?> RefreshAsync(string refreshToken)
        {
            var resp = await _client.Http.PostAsJsonAsync("/auth/v1/token?grant_type=refresh_token", new { refresh_token = refreshToken });
            if (!resp.IsSuccessStatusCode) return null;

            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null)
            {
                await StoreSessionAsync(auth);
            }

            return auth;
        }

        public async Task SignOutAsync()
        {
            _client.SetAuthToken(null);

            try
            {
                Microsoft.Maui.Storage.SecureStorage.Remove(AccessTokenKey);
                Microsoft.Maui.Storage.SecureStorage.Remove(RefreshTokenKey);
                await Task.CompletedTask;
            }
            catch
            {
            }
        }

        public async Task<string?> GetCurrentUserIdAsync()
        {
            try
            {
                var resp = await _client.Http.GetAsync("/auth/v1/user");
                if (!resp.IsSuccessStatusCode) return null;

                var user = await resp.Content.ReadFromJsonAsync<UserResponse>();
                return user?.Id;
            }
            catch
            {
                return null;
            }
        }

        private record UserResponse([property: JsonPropertyName("id")] string Id);
    }
}