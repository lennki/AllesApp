using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class EventItem : Entity
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("start_date")]
        public DateTime Start { get; set; }

        [JsonPropertyName("end_date")]
        public DateTime End { get; set; }

        [JsonPropertyName("all_day")]
        public bool AllDay { get; set; }

        [JsonPropertyName("color")]
        public string? Color { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("reminder_minutes")]
        public int? ReminderMinutes { get; set; }

        [JsonPropertyName("is_recurring")]
        public bool IsRecurring { get; set; }

        [JsonPropertyName("recurrence_pattern")]
        public string? RecurrencePattern { get; set; }

        [JsonPropertyName("recurrence_end_date")]
        public DateTime? RecurrenceEndDate { get; set; }

        [JsonPropertyName("owner_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? OwnerId { get; set; }
    }
}