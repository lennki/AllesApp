using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AllesApp.Services.AI.Models;
using System.IO;
using System.Diagnostics;

namespace AllesApp.Services.AI
{
    /// <summary>
    /// Minimal Google Gemini service scaffold. If no API key is configured it returns a simulated response.
    /// Replace the simulated branch with a real HTTP call when API credentials are available.
    /// </summary>
    public class GoogleGeminiService : IAIService
    {
        private readonly HttpClient _http;
        private readonly GoogleGeminiSettings _settings;

        public GoogleGeminiService(HttpClient http, GoogleGeminiSettings settings)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        private async Task<string> ListModelsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var listUrl = "https://generativelanguage.googleapis.com/v1/models";
                if (!string.IsNullOrWhiteSpace(_settings.ApiKey)) listUrl += $"?key={_settings.ApiKey}";

                var resp = await _http.GetAsync(listUrl, cancellationToken).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    return "(failed to list models: " + resp.StatusCode + ")";
                }

                var json = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("models", out var models) && models.ValueKind == JsonValueKind.Array)
                    {
                        var sb = new System.Text.StringBuilder();
                        foreach (var m in models.EnumerateArray())
                        {
                            if (m.TryGetProperty("name", out var n))
                            {
                                if (sb.Length > 0) sb.Append(", ");
                                sb.Append(n.GetString());
                            }
                        }
                        return sb.Length == 0 ? "(no models listed)" : sb.ToString();
                    }
                }
                catch { }

                return json;
            }
            catch (Exception ex)
            {
                return "(list models failed: " + ex.Message + ")";
            }
        }

        public async Task<AiResponse> GetResponseAsync(AiRequest request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                // No API key => simulated free-mode response for development
                await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                return new AiResponse
                {
                    Text = "[Simulierter Gemini-Reply] (API key fehlt) — Echo: " + request.Prompt
                };
            }

            var calenderFunctionsFile = Path.Combine(AppContext.BaseDirectory, "AddCalenderEvent.json");
            JsonElement? functionElement = null;
            JsonElement? functionArray = null;
            

            if (File.Exists(calenderFunctionsFile))
            {
                var functionsJson = File.ReadAllText(calenderFunctionsFile);
                using var funcDoc = JsonDocument.Parse(functionsJson);
                var root = funcDoc.RootElement;

                // Falls Datei { "function": { ... } }
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("function", out var inner))
                {
                    functionElement = inner.Clone();
                }
                // Falls Datei direkt ein Funktions-Objekt { "name": "...", "parameters": {...} }
                else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("name", out _))
                {
                    functionElement = root.Clone();
                }
                // Falls Datei ein Array [ {...}, {...} ]
                else if (root.ValueKind == JsonValueKind.Array)
                {
                    functionArray = root.Clone();
                }
            }


            var flashModel = "gemini-2.5-flash";
            var flashUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{flashModel}:generateContent";
            if (!string.IsNullOrWhiteSpace(_settings.ApiKey)) flashUrl += $"?key={_settings.ApiKey}";

            var flashBody = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = request.Prompt } } }
                },
                tools = new[]
                {
                    new { functionDeclarations = ""}
                }
            };

            var resp = await _http.PostAsJsonAsync(flashUrl, flashBody, cancellationToken).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                var ferr = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var models = await ListModelsAsync(cancellationToken).ConfigureAwait(false);
                return new AiResponse { Text = "[Gemini flash error] " + resp.StatusCode + ": " + ferr + "\nAvailable models: " + models };
            }
            
            var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            // Try to find a reasonable text field in the response
            if (doc.RootElement.TryGetProperty("candidates", out var cand) && cand.ValueKind == JsonValueKind.Array && cand.GetArrayLength() > 0)
            {
                var first = cand[0];

                if (first.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array) 
                {
                    // assemble textual parts
                    var sb = new System.Text.StringBuilder();
                    foreach (var part in parts.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out var t)) sb.Append(t.GetString());

                        if (part.TryGetProperty("functionCall", out var fc))
                        {
                            string? functionName = null;
                            JsonElement functionArgs = default;

                            if (fc.TryGetProperty("name", out var name))
                                functionName = name.GetString();

                            if (fc.TryGetProperty("args", out var args))
                                functionArgs = args.Clone();

                            Debug.WriteLine($"Function: {functionName}");
                            Debug.WriteLine($"Args: {functionArgs}");

                            // Hier würdest du später deinen Dispatcher aufrufen
                            // await _toolDispatcher.ExecuteAsync(functionName, functionArgs);
                        }
                    }
                    return new AiResponse { Text = sb.ToString() };
                    
                }
            }

            // fallback: return raw json
            return new AiResponse { Text = doc.RootElement.ToString() };
        }
    }
}
