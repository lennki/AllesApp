namespace AllesApp.Services.AI
{
    public class GoogleGeminiSettings
    {
        public string ApiKey { get; set; }
        // Default to a Gemini flash model suggested by the user
        public string Model { get; set; } = "gemini-2.0-flash";
        // Use v1beta endpoint which supports generateContent for Gemini flash models
        public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta/models";
    }
}
