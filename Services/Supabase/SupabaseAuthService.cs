using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AllesApp.Services.Supabase
{
    public class SupabaseAuthService
    {
        private readonly SupabaseClient _client;

        // Keys for SecureStorage
        private const string AccessTokenKey = "supabase_access_token";
        private const string RefreshTokenKey = "supabase_refresh_token";

        public SupabaseAuthService(SupabaseClient client)
        {
            _client = client;
        }

        // Call on app startup to restore tokens if present
        public async Task InitializeAsync()
        {
            try
            {
                var token = await Microsoft.Maui.Storage.SecureStorage.GetAsync(AccessTokenKey);
                if (!string.IsNullOrEmpty(token)) _client.SetAuthToken(token);
            }
            catch { /* ignore if secure storage not available */ }
        }

        public record SignInRequest([property: JsonPropertyName("email")] string Email, [property: JsonPropertyName("password")] string Password);
        public record AuthResponse([property: JsonPropertyName("access_token")] string AccessToken, [property: JsonPropertyName("refresh_token")] string RefreshToken, [property: JsonPropertyName("expires_in")] int ExpiresIn);

        // Sign in with email / password using Supabase Auth endpoint
        public async Task<AuthResponse?> SignInAsync(string email, string password)
        {
            var resp = await _client.Http.PostAsJsonAsync("/auth/v1/token?grant_type=password", new { email, password });
            if (!resp.IsSuccessStatusCode) return null;

            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null)
            {
                _client.SetAuthToken(auth.AccessToken);
                // persist tokens
                try
                {
                    await Microsoft.Maui.Storage.SecureStorage.SetAsync(AccessTokenKey, auth.AccessToken);
                    await Microsoft.Maui.Storage.SecureStorage.SetAsync(RefreshTokenKey, auth.RefreshToken);
                }
                catch { }
            }

            return auth;
        }

        // Sign up
        public async Task<AuthResponse?> SignUpAsync(string email, string password)
        {
            var resp = await _client.Http.PostAsJsonAsync("/auth/v1/signup", new { email, password });
            if (!resp.IsSuccessStatusCode) return null;
            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null)
            {
                _client.SetAuthToken(auth.AccessToken);
                try
                {
                    await Microsoft.Maui.Storage.SecureStorage.SetAsync(AccessTokenKey, auth.AccessToken);
                    await Microsoft.Maui.Storage.SecureStorage.SetAsync(RefreshTokenKey, auth.RefreshToken);
                }
                catch { }
            }
            return auth;
        }

        // Refresh token
        public async Task<AuthResponse?> RefreshAsync(string refreshToken)
        {
            var resp = await _client.Http.PostAsJsonAsync("/auth/v1/token?grant_type=refresh_token", new { refresh_token = refreshToken });
            if (!resp.IsSuccessStatusCode) return null;
            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null) _client.SetAuthToken(auth.AccessToken);
            return auth;
        }
        public async Task<string?> GetAccessTokenAsync()
        {
            try
            {
                return await Microsoft.Maui.Storage.SecureStorage.GetAsync(AccessTokenKey);
            }
            catch
            {
                return null;
            }
        }

        // Returns the current authenticated user's id (sub) by calling /auth/v1/user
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
