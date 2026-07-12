using System;
using System.Collections.Generic;
using System.Linq;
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

        private static string GetProjectRootDirectory()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (dir.GetFiles("AllesApp.csproj").Any())
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }

            return AppContext.BaseDirectory;
        }

        private static JsonElement? LoadFunctionDeclarations(string projectRoot, IEnumerable<string> toolNames = null)
        {
            // Build a name filter early so we can decide which files to include.
            var nameFilter = toolNames == null
                ? null
                : new HashSet<string>(toolNames.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()), StringComparer.OrdinalIgnoreCase);
            var includeAll = nameFilter == null || nameFilter.Count == 0;

            var jsonFiles = EnumerateToolDefinitionFiles(projectRoot).ToList();

            if (jsonFiles.Count == 0)
            {
                return null;
            }

            var declarations = new List<JsonElement>();
            foreach (var file in jsonFiles)
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(file));
                    if (doc.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        JsonElement declarationsElement = default;
                        if (doc.RootElement.TryGetProperty("functionDeclarations", out declarationsElement)
                            && declarationsElement.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in declarationsElement.EnumerateArray())
                            {
                                if (!item.TryGetProperty("name", out var nameProperty) || nameProperty.ValueKind != JsonValueKind.String)
                                {
                                    continue;
                                }

                                var name = nameProperty.GetString();
                                if (includeAll || (nameFilter != null && nameFilter.Contains(name)))
                                {
                                    declarations.Add(item.Clone());
                                }
                            }
                        }
                        else if (doc.RootElement.TryGetProperty("functions", out declarationsElement)
                            && declarationsElement.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in declarationsElement.EnumerateArray())
                            {
                                if (item.ValueKind != JsonValueKind.Object) continue;
                                var functionName = item.TryGetProperty("function", out var functionElement) && functionElement.ValueKind == JsonValueKind.Object
                                    ? functionElement.TryGetProperty("name", out var nestedName) && nestedName.ValueKind == JsonValueKind.String ? nestedName.GetString() : null
                                    : null;
                                if (includeAll || (nameFilter != null && functionName != null && nameFilter.Contains(functionName)))
                                {
                                    declarations.Add(item.Clone());
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to load tool declarations from {file}: {ex.Message}");
                }
            }

            if (declarations.Count == 0)
            {
                return null;
            }

            using var mergedDoc = JsonDocument.Parse(JsonSerializer.Serialize(declarations));
            return mergedDoc.RootElement.Clone();
        }

        private static IEnumerable<string> EnumerateToolDefinitionFiles(string projectRoot)
        {
            var jsonFilesSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var candidateDirs = new[]
            {
                Path.Combine(projectRoot, "ToolDefinitions"),
                Path.Combine(projectRoot, "Services", "Tools", "ToolDefinitions")
            };

            foreach (var dir in candidateDirs.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (var file in Directory.EnumerateFiles(dir, "*.json", SearchOption.TopDirectoryOnly))
                    {
                        jsonFilesSet.Add(file);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to enumerate tool definition directory {dir}: {ex.Message}");
                }
            }

            return jsonFilesSet.OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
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

            var projectRoot = GetProjectRootDirectory();
            var functionDeclarations = LoadFunctionDeclarations(projectRoot, ParseRequestedToolNames(request));

            var model = string.IsNullOrWhiteSpace(_settings.Model) ? "gemini-2.0-flash-lite" : _settings.Model;
            var flashUrl = $"{_settings.Endpoint}/{model}:generateContent";
            if (!string.IsNullOrWhiteSpace(_settings.ApiKey)) flashUrl += $"?key={_settings.ApiKey}";

            object flashBody;
            if (functionDeclarations.HasValue)
            {
                flashBody = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = request.Prompt } } }
                    },
                    tools = new[]
                    {
                        new { functionDeclarations = functionDeclarations.Value }
                    }
                };
            }
            else
            {
                flashBody = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = request.Prompt } } }
                    }
                };
            }

            var json = JsonSerializer.Serialize(
                flashBody,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            Debug.WriteLine(json);

            var resp = await _http.PostAsJsonAsync(flashUrl, flashBody, cancellationToken).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                var ferr = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var models = await ListModelsAsync(cancellationToken).ConfigureAwait(false);
                return new AiResponse { Text = "[Gemini flash error] " + resp.StatusCode + ": " + ferr + "\nAvailable models: " + models };
            }
            
            var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));

            if (doc.RootElement.TryGetProperty("candidates", out var cand) && cand.ValueKind == JsonValueKind.Array && cand.GetArrayLength() > 0)
            {
                var first = cand[0];

                if (first.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array) 
                {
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

                            Debug.WriteLine(sb.ToString());
                            Debug.WriteLine($"Function: {functionName}");
                            Debug.WriteLine($"Args: {functionArgs}");

                            ToolCall tool = new ToolCall
                            {
                                Tool = functionName,
                                Input = functionArgs.GetRawText()
                            };
                            return new AiResponse { Text = sb.ToString(), ToolCall = tool };
                        }
                    }
                    return new AiResponse { Text = sb.ToString() };
                }
            }
            return new AiResponse { Text = doc.RootElement.ToString() };
        }

        private static IEnumerable<string> ParseRequestedToolNames(AiRequest request)
        {
            if (request?.Metadata == null || request.Metadata.Count == 0)
            {
                return Array.Empty<string>();
            }

            if (request.Metadata.TryGetValue("tool_names", out var toolNames) && !string.IsNullOrWhiteSpace(toolNames))
            {
                return toolNames
                    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(name => name.Trim())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .ToArray();
            }

            if (request.Metadata.TryGetValue("tool_name", out var toolName) && !string.IsNullOrWhiteSpace(toolName))
            {
                return new[] { toolName.Trim() };
            }

            return Array.Empty<string>();
        }
    }
}