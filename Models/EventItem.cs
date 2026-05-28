using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class EventItem : Entity
    {
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("start")]
        public DateTime Start { get; set; }

        [JsonPropertyName("end")]
        public DateTime End { get; set; }

        // Owner can be a user (owner_user_id) or a group (owner_group_id)
        [JsonPropertyName("owner_user_id")]
        public Guid OwnerUserId { get; set; }

        [JsonPropertyName("owner_group_id")]
        public Guid? OwnerGroupId { get; set; }

        // Attendees handled by event_attendees join table (event_id, user_id)
        // Attachments handled by event_attachments (event_id, file_id)
    }
}
