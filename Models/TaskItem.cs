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

        [JsonPropertyName("user_id")]
        public Guid UserId
        {
            get => CreatorId;
            set => CreatorId = value;
        }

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

        // Neu: Referenz auf die Liste
        [JsonPropertyName("list_id")]
        public Guid? ListId { get; set; }
    }
}