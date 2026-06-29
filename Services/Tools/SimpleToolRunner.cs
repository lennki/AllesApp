using System;
using System.Threading;
using System.Threading.Tasks;

namespace AllesApp.Services.Tools
{
    /// <summary>
    /// Minimal tool runner for development. Supports an "echo" tool and a placeholder "open_file" tool.
    /// Extend with careful validation when adding capabilities that touch the filesystem or run commands.
    /// </summary>
    public class SimpleToolRunner : IToolRunner
    {
        public Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (request.Tool == "add_calendar_event" || request.Tool == "open_file")
            {
                // For safety, we don't implement these tools in the simple runner.
                // In a real implementation, you would add proper validation and security checks here.
                // where should this be implemented? In the main app or in the AI service? For now, we just return a not implemented message.
                return Task.FromResult(new ToolResult { Success = false, Output = $"{request.Tool} not implemented for safety in simple runner" });
            }
            ")
            return request.Tool switch
            {
                "echo" => Task.FromResult(new ToolResult { Success = true, Output = request.Input ?? string.Empty }),
                "open_file" => Task.FromResult(new ToolResult { Success = false, Output = "open_file not implemented for safety in simple runner" }),
                _ => Task.FromResult(new ToolResult { Success = false, Output = $"Unknown tool: {request.Tool}" })
            };
        }
    }
}
