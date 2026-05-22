using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class Group : Entity
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        // Memberships and shared files are represented by join tables in Supabase
        // user_groups (user_id, group_id) and group_files (group_id, file_id)
    }
}
