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
        private readonly string _keyName;

        public SupabaseRepository(SupabaseClient client, string table, string keyName = "id")
        {
            _client = client;
            _table = table;
            _keyName = keyName;
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            var resp = await _client.Http.GetAsync($"/rest/v1/{_table}?select=*");
            var json = await resp.Content.ReadAsStringAsync();
            System.Diagnostics.Debug.WriteLine($"Supabase GET {_table}: {resp.StatusCode} - {json}");
            resp.EnsureSuccessStatusCode();
            return JsonSerializer.Deserialize<IEnumerable<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<T> GetAsync(Guid id)
        {
            // for user_profiles table the primary column is user_id; allow override by generic type
            var key = _keyName;
            if (typeof(T).Name == nameof(AllesApp.Models.UserProfile) && _table == "user_profiles") key = "user_id";
            var resp = await _client.Http.GetAsync($"/rest/v1/{_table}?{key}=eq.{id}&select=*");
            var json = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Supabase GET failed {resp.StatusCode}: {json}");
            }
            var arr = JsonSerializer.Deserialize<List<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return arr?.Count > 0 ? arr[0] : null;
        }

        public async Task<T> AddAsync(T item)
        {
            EnsureItemId(item);

            // include select so Supabase returns the created row
            var resp = await _client.Http.PostAsJsonAsync($"/rest/v1/{_table}?select=*", item);
            var json = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Supabase POST failed {resp.StatusCode}: {json}");
            }
            var arr = JsonSerializer.Deserialize<List<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return arr?.Count > 0 ? arr[0] : null;
        }

        public async Task<T> UpdateAsync(Guid id, T item)
        {
            var key = _keyName;
            if (typeof(T).Name == nameof(AllesApp.Models.UserProfile) && _table == "user_profiles") key = "user_id";
            var resp = await _client.Http.PatchAsJsonAsync($"/rest/v1/{_table}?{key}=eq.{id}&select=*", item);
            var json = await resp.Content.ReadAsStringAsync();
            System.Diagnostics.Debug.WriteLine($"Supabase PATCH {_table}: {resp.StatusCode} - {json}");
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Supabase PATCH failed {resp.StatusCode}: {json}");
            }
            var arr = JsonSerializer.Deserialize<List<T>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return arr?.Count > 0 ? arr[0] : null;
        }

        public async Task DeleteAsync(Guid id)
        {
            var key = _keyName;
            if (typeof(T).Name == nameof(AllesApp.Models.UserProfile) && _table == "user_profiles") key = "user_id";
            var resp = await _client.Http.DeleteAsync($"/rest/v1/{_table}?{key}=eq.{id}");
            var json = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Supabase DELETE failed {resp.StatusCode}: {json}");
            }
        }

        private static void EnsureItemId(T item)
        {
            var idProperty = typeof(T).GetProperty("Id");
            if (idProperty == null || idProperty.PropertyType != typeof(Guid) || !idProperty.CanWrite)
            {
                return;
            }

            var current = (Guid)(idProperty.GetValue(item) ?? Guid.Empty);
            if (current == Guid.Empty)
            {
                idProperty.SetValue(item, Guid.NewGuid());
            }
        }
    }
}