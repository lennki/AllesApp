using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    // Lightweight conversation model to group messages
    public class Conversation : Entity
    {
        [JsonPropertyName("title")]
        public string Title { get; set; }

        // For direct conversation between users, use conversation_participants join table
        [JsonPropertyName("group_id")]
        public Guid? GroupId { get; set; }

        // Messages stored in chat_messages table and linked by conversation_id
    }
}
