using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AllesApp.Services.AI.Models;
using System.IO;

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

            // Build a request payload for Google Generative Language API (example). The exact shape
            // depends on the model/version. This method is intentionally conservative: it sends a generic
            // POST to {Endpoint}/{Model}:generateText and returns first textual response.

            // First attempt: common v1beta2 generateText shape
            var url = $"{_settings.Endpoint}/{_settings.Model}:generateText";

            // lade Funktionsschema (unterstützt Objekt oder Array; unterstützt auch wrapper { "function": { ... } })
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

            // Baue Payload sauber: entweder functions = [obj] oder functions = array oder gar kein functions-Feld
            object payload;
            var promptPart = new { prompt = new { text = request.Prompt } };

            if (functionArray.HasValue)
            {
                payload = new { prompt = new { text = request.Prompt }, functions = functionArray.Value };
            }
            else if (functionElement.HasValue)
            {
                // Einzelnes Funktions-Objekt als Array übergeben
                payload = new { prompt = new { text = request.Prompt }, functions = new[] { functionElement.Value } };
            }
            else
            {
                payload = promptPart;
            }

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(payload, options: new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            };
            // Prefer API key as header when available
            if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
                httpRequest.Headers.Add("X-Goog-Api-Key", _settings.ApiKey);

            var resp = await _http.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);

            // If the first endpoint returned 404 (model not found / endpoint mismatch), try an alternative
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                try
                {
                    // Some examples use v1beta and a :generateContent endpoint with a different payload shape.
                    // Try that variant using API key as query parameter (some endpoints accept either header or key query).
                    var altUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{_settings.Model}:generateContent";
                    if (!string.IsNullOrWhiteSpace(_settings.ApiKey)) altUrl += $"?key={_settings.ApiKey}";

                    var altBody = new
                    {
                        contents = new[]
                        {
                            new
                            {
                                parts = new[] { new { text = request.Prompt } }
                            }
                        }
                    };

                    var altResp = await _http.PostAsJsonAsync(altUrl, altBody, cancellationToken).ConfigureAwait(false);
                    if (!altResp.IsSuccessStatusCode)
                    {
                        var err = await altResp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                        // If alt also fails, try the v1beta gemini-2.5-flash generateContent endpoint as requested
                        try
                        {
                            var flashModel = "gemini-2.5-flash";
                            var flashUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{flashModel}:generateContent";
                            if (!string.IsNullOrWhiteSpace(_settings.ApiKey)) flashUrl += $"?key={_settings.ApiKey}";

                            var flashBody = new
                            {
                                contents = new[]
                                {
                                    new { parts = new[] { new { text = request.Prompt } } }
                                }
                            };

                            var flashResp = await _http.PostAsJsonAsync(flashUrl, flashBody, cancellationToken).ConfigureAwait(false);
                            if (!flashResp.IsSuccessStatusCode)
                            {
                                var ferr = await flashResp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                                var models = await ListModelsAsync(cancellationToken).ConfigureAwait(false);
                                return new AiResponse { Text = "[Gemini flash error] " + flashResp.StatusCode + ": " + ferr + "\nAlt error: " + err + "\nAvailable models: " + models };
                            }

                            var flashJson = await flashResp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                            try
                            {
                                var docFlash = JsonDocument.Parse(flashJson);
                                return new AiResponse { Text = docFlash.RootElement.ToString() };
                            }
                            catch
                            {
                                return new AiResponse { Text = flashJson };
                            }
                        }
                        catch (Exception ex2)
                        {
                            var models = await ListModelsAsync(cancellationToken).ConfigureAwait(false);
                            return new AiResponse { Text = "[Gemini alt error] " + altResp.StatusCode + ": " + err + "\nFlash attempt exception: " + ex2.Message + "\nAvailable models: " + models };
                        }
                    }

                    var altJson = await altResp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    try
                    {
                        var docAlt = JsonDocument.Parse(altJson);
                        return new AiResponse { Text = docAlt.RootElement.ToString() };
                    }
                    catch
                    {
                        return new AiResponse { Text = altJson };
                    }
                }
                catch (Exception ex)
                {
                    var models = await ListModelsAsync(cancellationToken).ConfigureAwait(false);
                    return new AiResponse { Text = "[Gemini alt exception] " + ex.Message + "\nAvailable models: " + models };
                }
            }

            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                return new AiResponse { Text = "[Gemini error] " + resp.StatusCode + ": " + err };
            }

            var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            // Try to find a reasonable text field in the response
            if (doc.RootElement.TryGetProperty("candidates", out var cand) && cand.ValueKind == JsonValueKind.Array && cand.GetArrayLength() > 0)
            {
                var first = cand[0];
                if (first.TryGetProperty("output", out var output) && output.ValueKind == JsonValueKind.String)
                {
                    return new AiResponse { Text = output.GetString() };
                }
                if (first.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
                {
                    // assemble textual parts
                    var sb = new System.Text.StringBuilder();
                    foreach (var part in content.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out var t)) sb.Append(t.GetString());
                    }
                    return new AiResponse { Text = sb.ToString() };
                }
            }

            // fallback: return raw json
            return new AiResponse { Text = doc.RootElement.ToString() };
        }
    }
}
