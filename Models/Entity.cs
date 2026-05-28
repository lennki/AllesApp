using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public abstract class Entity
    {
        // Postgres / Supabase uses UUIDs
        [JsonPropertyName("id")]
        public Guid Id { get; set; } = Guid.NewGuid();

        // created_at / updated_at are common in Supabase setups
        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("updated_at")]
        public DateTime? UpdatedAt { get; set; }
    }
}
