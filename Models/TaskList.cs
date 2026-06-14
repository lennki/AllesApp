using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class TaskList : Entity
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        // Owner / Creator
        [JsonPropertyName("user_id")]
        public Guid UserId { get; set; }
    }
}