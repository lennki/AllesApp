using System;
using System.Net.Http;
using System.Net.Http.Headers;

namespace AllesApp.Services.Supabase
{
    public class SupabaseClient
    {
        private readonly HttpClient _http;
        public string BaseUrl { get; }

        public SupabaseClient(string url, string apiKey)
        {
            BaseUrl = url?.TrimEnd('/') ?? throw new ArgumentNullException(nameof(url));
            _http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
            // Set API key header for Supabase REST
            _http.DefaultRequestHeaders.Add("apikey", apiKey);
            // Ask PostgREST to return representations on write operations by default
            _http.DefaultRequestHeaders.Add("Prefer", "return=representation");
            // Do not pre-set Authorization here; it will be set when a user authenticates.
        }

        public HttpClient Http => _http;

        public void SetAuthToken(string? token)
        {
            // remove existing
            _http.DefaultRequestHeaders.Authorization = null;
            if (!string.IsNullOrEmpty(token))
            {
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
    }
}
