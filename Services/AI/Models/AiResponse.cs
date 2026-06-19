using System.Text.Json.Serialization;

namespace AllesApp.Services.AI.Models
{
    public class AiResponse
    {
        [JsonPropertyName("text")]
        public string Text { get; set; }

        // Optional tool call instruction (tool name + input)
        [JsonPropertyName("tool_call")]
        public ToolCall ToolCall { get; set; }
    }

    public class ToolCall
    {
        [JsonPropertyName("tool")]
        public string Tool { get; set; }

        [JsonPropertyName("input")]
        public string Input { get; set; }
    }
}
