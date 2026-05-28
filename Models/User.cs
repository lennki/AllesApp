using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class User : Entity
    {
        [JsonPropertyName("username")]
        public string Username { get; set; }

        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; }

        [JsonPropertyName("email")]
        public string Email { get; set; }

        // Use join table user_groups in the DB; keep model lightweight
        [JsonPropertyName("avatar_url")]
        public string? AvatarUrl { get; set; }

        // local-only markers should not be sent to server in production
        [JsonPropertyName("is_local_only")]
        public bool IsLocalOnly { get; set; } = false;
    }
}
