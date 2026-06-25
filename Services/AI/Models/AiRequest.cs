using System.Collections.Generic;

namespace AllesApp.Services.AI.Models
{
    public class AiRequest
    {
        public string Prompt { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
    }
}
