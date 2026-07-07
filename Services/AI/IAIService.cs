using System.Threading;
using System.Threading.Tasks;
using AllesApp.Services.AI.Models;

namespace AllesApp.Services.AI
{
    public interface IAIService
    {
        /// <summary>
        /// Send a prompt and receive a structured AI response (text + optional tool call).
        /// </summary>
        Task<AiResponse> GetResponseAsync(AiRequest request, CancellationToken cancellationToken = default);
    }
}
