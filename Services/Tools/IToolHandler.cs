using System.Threading;
using System.Threading.Tasks;

namespace AllesApp.Services.Tools
{
    public interface IToolHandler
    {
        string ToolName { get; }
        Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default);
    }
}
