using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace AllesApp.Services.Tools
{
    public class ToolRunner : IToolRunner
    {
        private readonly IReadOnlyDictionary<string, IToolHandler> _handlers;
        private readonly ILogger<ToolRunner> _logger;

        public ToolRunner(IEnumerable<IToolHandler> handlers, ILogger<ToolRunner> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            if (handlers == null) throw new ArgumentNullException(nameof(handlers));

            var dictionary = new Dictionary<string, IToolHandler>(StringComparer.OrdinalIgnoreCase);
            foreach (var handler in handlers)
            {
                if (handler == null) continue;

                foreach (var toolName in handler.SupportedToolNames ?? System.Array.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(toolName)) continue;
                    if (!dictionary.ContainsKey(toolName))
                    {
                        dictionary[toolName] = handler;
                    }
                    else
                    {
                        _logger.LogWarning("Duplicate tool handler ignored: {ToolName}", toolName);
                    }
                }
            }

            _handlers = dictionary;
        }

        public Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (string.IsNullOrWhiteSpace(request.Tool))
            {
                return Task.FromResult(new ToolResult { Success = false, Output = "Tool name is required." });
            }

            if (!_handlers.TryGetValue(request.Tool, out var handler))
            {
                _logger.LogWarning("Unknown tool requested: {Tool}", request.Tool);
                return Task.FromResult(new ToolResult { Success = false, Output = $"Unknown tool: {request.Tool}" });
            }

            return handler.ExecuteAsync(request, cancellationToken);
        }
    }
}
