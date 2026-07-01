using System.Threading;
using System.Threading.Tasks;

namespace AllesApp.Services.Tools
{
    public class ToolResult
    {
        public bool Success { get; set; }
        public string Output { get; set; }
    }

    public class ToolCallRequest
    {
        public string Tool { get; set; }
        public string Input { get; set; }
    }

    public interface IToolRunner
    {
        Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default);
    }
}
