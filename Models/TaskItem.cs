using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public enum TaskPriority { Low, Normal, High }

    public class TaskItem : Entity
    {
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("creator_id")]
        public Guid CreatorId { get; set; }

        // Assignment can be to single user or a group
        [JsonPropertyName("assigned_to_user_id")]
        public Guid? AssignedToUserId { get; set; }

        [JsonPropertyName("assigned_to_group_id")]
        public Guid? AssignedToGroupId { get; set; }

        [JsonPropertyName("due_date")]
        public DateTime? DueDate { get; set; }

        [JsonPropertyName("priority")]
        public TaskPriority Priority { get; set; } = TaskPriority.Normal;

        [JsonPropertyName("is_completed")]
        public bool IsCompleted { get; set; } = false;

        // Attachments will be handled via a task_attachments join table (task_id, file_id)
    }
}
