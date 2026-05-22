using System;
using System.Text.Json.Serialization;

namespace AllesApp.Models
{
    public enum FileType { Unknown, Text, Pdf, Image, Other }

    public class FileResource : Entity
    {
        [JsonPropertyName("file_name")]
        public string FileName { get; set; }

        [JsonPropertyName("content_type")]
        public string ContentType { get; set; }

        [JsonPropertyName("size")]
        public long Size { get; set; }

        // For Supabase storage, Location can be a public URL or path
        [JsonPropertyName("location")]
        public string Location { get; set; }

        [JsonPropertyName("type")]
        public FileType Type { get; set; } = FileType.Other;

        [JsonPropertyName("owner_user_id")]
        public Guid? OwnerUserId { get; set; }

        [JsonPropertyName("owner_group_id")]
        public Guid? OwnerGroupId { get; set; }
    }
}
