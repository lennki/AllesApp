using System;
using System.Net.Http;
using System.Net.Http.Headers;

namespace AllesApp.Services.Supabase
{
    public class SupabaseClient
    {
        private readonly HttpClient _http;
        public string BaseUrl { get; }

        public string Url { get; }
        public string ApiKey { get; }

        public SupabaseClient(string url, string apiKey)
        {
            Url = url?.TrimEnd('/') ?? throw new ArgumentNullException(nameof(url));
            ApiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));

            _http = new HttpClient { BaseAddress = new Uri(Url) };
            _http.DefaultRequestHeaders.Add("apikey", ApiKey);
            _http.DefaultRequestHeaders.Add("Prefer", "return=representation");
        }

        public HttpClient Http => _http;

        public void SetAuthToken(string? token)
        {
            _http.DefaultRequestHeaders.Authorization = null;

            if (!string.IsNullOrWhiteSpace(token))
            {
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        public void ClearAuthToken()
        {
            _http.DefaultRequestHeaders.Authorization = null;
        }
    }
}