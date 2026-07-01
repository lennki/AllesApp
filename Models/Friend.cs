using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class Friend
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; } = Guid.NewGuid();

        [JsonPropertyName("user_id")]
        public Guid UserId { get; set; }

        [JsonPropertyName("friend_id")]
        public Guid FriendId { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
