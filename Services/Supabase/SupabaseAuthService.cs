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

        public SupabaseAuthService(SupabaseClient client)
        {
            _client = client;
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
            }

            return auth;
        }

        // Sign up
        public async Task<AuthResponse?> SignUpAsync(string email, string password)
        {
            var resp = await _client.Http.PostAsJsonAsync("/auth/v1/signup", new { email, password });
            if (!resp.IsSuccessStatusCode) return null;
            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null) _client.SetAuthToken(auth.AccessToken);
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
    }
}
