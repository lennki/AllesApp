using System;
using System.Text.Json.Serialization;

namespace AllesApp.Services.ChatEncryption
{
    public class ChatEncryptionEnvelope
    {
        [JsonPropertyName("v")]
        public int Version { get; set; } = 1;

        [JsonPropertyName("sender")]
        public Guid SenderId { get; set; }

        [JsonPropertyName("recipient")]
        public Guid RecipientId { get; set; }

        [JsonPropertyName("nonce")]
        public string Nonce { get; set; } = string.Empty;

        [JsonPropertyName("payload")]
        public string Payload { get; set; } = string.Empty;
    }
}
