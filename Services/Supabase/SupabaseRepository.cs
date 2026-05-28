using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace AllesApp.Services.Supabase
{
    public class SupabaseRepository<T> where T : class
    {
        private readonly SupabaseClient _client;
        private readonly string _table;

        public SupabaseRepository(SupabaseClient client, string table)
        {
            _client = client;
            _table = table;
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            var resp = await _client.Http.GetAsync($"/rest/v1/{_table}?select=*");
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<IEnumerable<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<T> GetAsync(Guid id)
        {
            var resp = await _client.Http.GetAsync($"/rest/v1/{_table}?id=eq.{id}&select=*");
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            var arr = JsonSerializer.Deserialize<List<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return arr?.Count > 0 ? arr[0] : null;
        }

        public async Task<T> AddAsync(T item)
        {
            var resp = await _client.Http.PostAsJsonAsync($"/rest/v1/{_table}", item);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            var arr = JsonSerializer.Deserialize<List<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return arr?.Count > 0 ? arr[0] : null;
        }

        public async Task<T> UpdateAsync(Guid id, T item)
        {
            var resp = await _client.Http.PatchAsJsonAsync($"/rest/v1/{_table}?id=eq.{id}", item);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            var arr = JsonSerializer.Deserialize<List<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return arr?.Count > 0 ? arr[0] : null;
        }

        public async Task DeleteAsync(Guid id)
        {
            var resp = await _client.Http.DeleteAsync($"/rest/v1/{_table}?id=eq.{id}");
            resp.EnsureSuccessStatusCode();
        }
    }
}
