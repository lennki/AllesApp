using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class TaskList : Entity
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        // Owner / Creator
        [JsonPropertyName("creator_id")]
        public Guid CreatorId { get; set; }
    }
}