using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class ChatMessage : Entity
    {
        [JsonPropertyName("sender_id")]
        public Guid SenderId { get; set; }

        [JsonPropertyName("recipient_user_id")]
        public Guid RecipientUserId { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("sent_at")]
        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("read_at")]
        public DateTime? ReadAt { get; set; }

        [JsonPropertyName("attachment_id")]
        public Guid? AttachmentId { get; set; }

        [JsonIgnore]
        public string SenderDisplayName { get; set; } = "Unbekannt";
    }
}