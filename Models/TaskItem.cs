using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public enum TaskPriority { Low, Normal, High }

    public class TaskItem : Entity, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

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
        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsCompleted)); }
        }
        private string _status = "incomplete";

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
            set
            {
                var newStatus = value ? "complete" : "incomplete";
                if (string.Equals(Status, newStatus, StringComparison.OrdinalIgnoreCase)) return;
                Status = newStatus;
                // Status-Setter feuert PropertyChanged für IsCompleted bereits.
            }
        }
    }
}