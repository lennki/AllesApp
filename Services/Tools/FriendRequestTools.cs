using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services;
using AllesApp.Services.Supabase;
using Microsoft.Extensions.Logging;

namespace AllesApp.Services.Tools
{
    public class FriendRequestTools : IToolHandler
    {
        private readonly IFriendRequestService _friendRequestService;
        private readonly ILogger<FriendRequestTools> _logger;
        private readonly SupabaseAuthService _authService;

        public IReadOnlyCollection<string> SupportedToolNames => new[] { "get_friend_requests", "set_friend_requests" };

        public FriendRequestTools(IFriendRequestService friendRequestService, ILogger<FriendRequestTools> logger, SupabaseAuthService authService)
        {
            _friendRequestService = friendRequestService ?? throw new ArgumentNullException(nameof(friendRequestService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _authService = authService;
        }

        public async Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (string.Equals(request.Tool, "get_friend_requests", StringComparison.OrdinalIgnoreCase))
                return await HandleGetFriendRequestsAsync(request.Input, cancellationToken);

            if (string.Equals(request.Tool, "set_friend_requests", StringComparison.OrdinalIgnoreCase))
                return await HandleSetFriendRequestsAsync(request.Input, cancellationToken);

            return new ToolResult { Success = false, Output = $"Unknown tool: {request.Tool}" };
        }

        private async Task<ToolResult> HandleGetFriendRequestsAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var payload = JsonSerializer.Deserialize<GetFriendRequestsRequest>(input ?? "{}", options) ?? new GetFriendRequestsRequest();

                var currentUserId = await GetCurrentUserIdAsync();
                if (!currentUserId.HasValue)
                {
                    return new ToolResult { Success = false, Output = "Aktueller Benutzer konnte nicht ermittelt werden." };
                }

                var requests = (await _friendRequestService.GetIncomingRequestsAsync(currentUserId.Value))
                    .Where(r => string.IsNullOrWhiteSpace(r.Status) || string.Equals(r.Status, "pending", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (!string.IsNullOrWhiteSpace(payload.Friend) || !string.IsNullOrWhiteSpace(payload.Name))
                {
                    var filter = Normalize(payload.Friend ?? payload.Name);
                    requests = requests.Where(r => MatchesFilter(r, filter)).ToList();
                }

                if (requests.Count == 0)
                {
                    return new ToolResult { Success = true, Output = "Keine offenen Freundschaftsanfragen gefunden." };
                }

                var lines = requests.Select(r => $"- {GetDisplayName(r)} ({GetReceiverName(r)}) ({r.Id})").ToList();
                return new ToolResult
                {
                    Success = true,
                    Output = "Offene Freundschaftsanfragen:\n" + string.Join("\n", lines)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Abrufen von Freundschaftsanfragen.");
                return new ToolResult { Success = false, Output = "Fehler beim Abrufen von Freundschaftsanfragen: " + ex.Message };
            }
        }

        private async Task<ToolResult> HandleSetFriendRequestsAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var payload = JsonSerializer.Deserialize<SetFriendRequestsRequest>(input ?? "{}", options) ?? new SetFriendRequestsRequest();

                var action = Normalize(payload.Action);
                if (string.IsNullOrWhiteSpace(action))
                {
                    return new ToolResult { Success = false, Output = "Bitte gib eine Aktion an: annehmen oder ablehnen." };
                }

                var isAccept = action is "accept" or "annehmen" or "yes";
                var isReject = action is "reject" or "ablehnen" or "no";
                if (!isAccept && !isReject)
                {
                    return new ToolResult { Success = false, Output = "Unbekannte Aktion. Erlaubt: annehmen, ablehnen." };
                }

                var currentUserId = await GetCurrentUserIdAsync();
                if (!currentUserId.HasValue)
                {
                    return new ToolResult { Success = false, Output = "Aktueller Benutzer konnte nicht ermittelt werden." };
                }

                var requests = (await _friendRequestService.GetIncomingRequestsAsync(currentUserId.Value))
                    .Where(r => string.IsNullOrWhiteSpace(r.Status) || string.Equals(r.Status, "pending", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (payload.All == true || string.Equals(Normalize(payload.AllAsText), "all", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var request in requests)
                    {
                        if (isAccept) await _friendRequestService.AcceptRequestAsync(request.Id);
                        else await _friendRequestService.RejectRequestAsync(request.Id);
                    }

                    return new ToolResult
                    {
                        Success = true,
                        Output = $"{(isAccept ? "Akzeptiert" : "Abgelehnt")} {requests.Count} offene Freundschaftsanfrage(n)."
                    };
                }

                var filter = Normalize(payload.Friend ?? payload.Name ?? payload.Id);
                if (string.IsNullOrWhiteSpace(filter))
                {
                    return new ToolResult { Success = false, Output = "Bitte gib entweder einen Namen/Freund oder all=true an." };
                }

                requests = requests.Where(r => MatchesFilter(r, filter)).ToList();
                if (requests.Count == 0)
                {
                    return new ToolResult { Success = true, Output = "Keine passende offene Freundschaftsanfrage gefunden." };
                }

                foreach (var request in requests)
                {
                    if (isAccept) await _friendRequestService.AcceptRequestAsync(request.Id);
                    else await _friendRequestService.RejectRequestAsync(request.Id);
                }

                return new ToolResult
                {
                    Success = true,
                    Output = $"{(isAccept ? "Akzeptiert" : "Abgelehnt")} {requests.Count} passende Anfrage(n)."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Verarbeiten von Freundschaftsanfragen.");
                return new ToolResult { Success = false, Output = "Fehler beim Verarbeiten von Freundschaftsanfragen: " + ex.Message };
            }
        }

        private async Task<Guid?> GetCurrentUserIdAsync()
        {
            if (_authService == null)
            {
                return null;
            }

            var currentUserIdText = await _authService.GetCurrentUserIdAsync();
            return Guid.TryParse(currentUserIdText, out var currentUserId) ? currentUserId : null;
        }

        private static bool MatchesFilter(FriendRequest request, string filter)
        {
            if (string.IsNullOrWhiteSpace(filter)) return false;

            var candidates = new[]
            {
                request.SenderName,
                request.SenderId.ToString(),
                request.Id.ToString()
            };

            return candidates.Any(candidate => !string.IsNullOrWhiteSpace(candidate) && candidate.Contains(filter, StringComparison.OrdinalIgnoreCase));
        }

        private static string GetDisplayName(FriendRequest request)
        {
            return string.IsNullOrWhiteSpace(request.SenderName) ? request.SenderId.ToString() : request.SenderName;
        }

        private static string GetReceiverName(FriendRequest request)
        {
            return string.IsNullOrWhiteSpace(request.ReceiverName) ? request.ReceiverId.ToString() : request.ReceiverName;
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private class GetFriendRequestsRequest
        {
            public string Friend { get; set; }
            public string Name { get; set; }
        }

        private class SetFriendRequestsRequest
        {
            public string Action { get; set; }
            public string Friend { get; set; }
            public string Name { get; set; }
            public string Id { get; set; }
            public bool? All { get; set; }
            public string AllAsText { get; set; }
        }
    }
}
