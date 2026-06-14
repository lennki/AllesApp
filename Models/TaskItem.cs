using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public enum TaskPriority { Low, Normal, High }

    public class TaskItem : Entity
    {
        // Supabase: title
        [JsonPropertyName("title")]
        public string Title { get; set; }

        // Supabase: notes
        [JsonPropertyName("notes")]
        public string? Notes { get; set; }

        // Supabase: list_id
        [JsonPropertyName("list_id")]
        public Guid? ListId { get; set; }

        // Supabase: status ("open", "complete", "incomplete")
        [JsonPropertyName("status")]
        public string Status { get; set; } = "open";

        // Supabase: due_at
        [JsonPropertyName("due_at")]
        public DateTime? DueAt { get; set; }

        // Neu: priority mapped to DB-Spalte "priority" als String-Enum
        [JsonPropertyName("priority")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TaskPriority Priority { get; set; } = TaskPriority.Normal;

        // Serialisiertes UserId-Feld falls benötigt
        [JsonPropertyName("user_id")]
        public Guid? UserId { get; set; }

        // Aliase / UI-only
        [JsonIgnore]
        public bool IsCompleted
        {
            get => string.Equals(Status, "complete", StringComparison.OrdinalIgnoreCase);
            set => Status = value ? "complete" : "open";
        }

        // Falls du noch alte Namen im Code hast, markiere sie JsonIgnore
        [JsonIgnore]
        public string? Description { get => Notes; set => Notes = value; }
    }
}