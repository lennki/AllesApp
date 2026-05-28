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
            _http = new HttpClient { BaseAddress = new Uri(url) };
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            _http.DefaultRequestHeaders.Add("apikey", apiKey);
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
