using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public class FriendLink
    {
        [JsonPropertyName("user_id")]
        public Guid UserId { get; set; }

        [JsonPropertyName("friend_id")]
        public Guid FriendId { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime? CreatedAt { get; set; }
    }
}