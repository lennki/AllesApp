using System;
using System.Net.Http;
using System.Net.Http.Headers;

namespace AllesApp.Services.Supabase
{
    public class SupabaseClient
    {
        private readonly HttpClient _http;

        public SupabaseClient(string url, string apiKey)
        {
            // Entferne abschließende Slashes, damit /rest/v1 nicht doppelt vorkommt
            var baseUrl = url?.TrimEnd('/') ?? throw new ArgumentNullException(nameof(url));
            _http = new HttpClient { BaseAddress = new Uri(baseUrl) };
            _http.DefaultRequestHeaders.Add("apikey", apiKey);
            _http.DefaultRequestHeaders.Add("Prefer", "return=representation");
        }

        public HttpClient Http => _http;

        public void SetAuthToken(string? token)
        {
            _http.DefaultRequestHeaders.Authorization = null;
            if (!string.IsNullOrEmpty(token))
            {
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
    }
}