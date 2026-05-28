using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class ChatMessage : Entity
    {
        [JsonPropertyName("sender_id")]
        public Guid SenderId { get; set; }

        // Optional: conversation (1:1 or group) using conversation table
        [JsonPropertyName("conversation_id")]
        public Guid? ConversationId { get; set; }

        [JsonPropertyName("recipient_user_id")]
        public Guid? RecipientUserId { get; set; }

        [JsonPropertyName("recipient_group_id")]
        public Guid? RecipientGroupId { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyName("sent_at")]
        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        // Attachment references a FileResource id (file_id)
        [JsonPropertyName("attachment_id")]
        public Guid? AttachmentId { get; set; }
    }
}
