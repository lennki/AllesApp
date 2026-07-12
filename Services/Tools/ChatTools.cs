using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Chat;
using AllesApp.Services.Supabase;
using Microsoft.Extensions.Logging;

namespace AllesApp.Services.Tools
{
    public class ChatTools : IToolHandler
    {
        private readonly ChatService _chatService;
        private readonly SupabaseAuthService _authService;
        private readonly SupabaseFriendService _friendService;
        private readonly ILogger<ChatTools> _logger;

        public IReadOnlyCollection<string> SupportedToolNames => new[] { "send_chat_message" };

        public ChatTools(
            ChatService chatService,
            SupabaseAuthService authService,
            SupabaseFriendService friendService,
            ILogger<ChatTools> logger)
        {
            _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _friendService = friendService ?? throw new ArgumentNullException(nameof(friendService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (string.Equals(request.Tool, "send_chat_message", StringComparison.OrdinalIgnoreCase))
                return await HandleSendChatMessageAsync(request.Input, cancellationToken);

            return new ToolResult { Success = false, Output = $"Unknown tool: {request.Tool}" };
        }

        private async Task<ToolResult> HandleSendChatMessageAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var payload = JsonSerializer.Deserialize<SendChatMessageRequest>(input ?? "{}", options)
                              ?? new SendChatMessageRequest();

                if (string.IsNullOrWhiteSpace(payload.Text))
                {
                    return new ToolResult { Success = false, Output = "Feld 'text' ist erforderlich." };
                }

                var currentUserIdText = await _authService.GetCurrentUserIdAsync();
                if (!Guid.TryParse(currentUserIdText, out var senderId))
                {
                    return new ToolResult { Success = false, Output = "Aktueller Benutzer konnte nicht ermittelt werden." };
                }

                var friends = await _friendService.GetFriendsAsync(senderId);
                if (friends == null || friends.Count == 0)
                {
                    return new ToolResult { Success = false, Output = "Es sind keine Freunde verfügbar." };
                }

                var recipient = ResolveRecipient(friends, payload);
                if (recipient == null)
                {
                    var knownFriends = string.Join(", ", friends
                        .Select(f => string.IsNullOrWhiteSpace(f.DisplayName) ? f.Username : f.DisplayName)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .Take(8));

                    return new ToolResult
                    {
                        Success = false,
                        Output = $"Freund nicht gefunden. Nutze 'friend' (Name) oder 'friendId' (GUID). Verfügbare Freunde: {knownFriends}"
                    };
                }

                if (string.IsNullOrWhiteSpace(recipient.ChatPublicKey))
                {
                    return new ToolResult
                    {
                        Success = false,
                        Output = $"Freund hat keinen öffentlichen Schlüssel konfiguriert. E2E-Verschlüsselung nicht möglich."
                    };
                }

                var message = new ChatMessage
                {
                    SenderId = senderId,
                    RecipientUserId = recipient.UserId,
                    Text = payload.Text.Trim(),
                    SentAt = DateTime.UtcNow
                };

                var sent = await _chatService.SendMessageAsync(message, recipient.ChatPublicKey);

                var recipientName = string.IsNullOrWhiteSpace(recipient.DisplayName)
                    ? (string.IsNullOrWhiteSpace(recipient.Username) ? recipient.UserId.ToString() : recipient.Username)
                    : recipient.DisplayName;

                return new ToolResult
                {
                    Success = true,
                    Output = $"Nachricht an '{recipientName}' gesendet (ID: {sent.Id})."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Senden einer Chat-Nachricht.");
                return new ToolResult
                {
                    Success = false,
                    Output = "Fehler beim Senden der Nachricht: " + ex.Message
                };
            }
        }

        private static UserProfile ResolveRecipient(List<UserProfile> friends, SendChatMessageRequest payload)
        {
            if (!string.IsNullOrWhiteSpace(payload.FriendId) && Guid.TryParse(payload.FriendId, out var friendId))
            {
                return friends.FirstOrDefault(f => f.UserId == friendId);
            }

            var friendText = Normalize(payload.Friend);
            if (friendText == null) return null;

            // zuerst exakte Treffer, dann contains
            var exact = friends.FirstOrDefault(f =>
                string.Equals(Normalize(f.DisplayName), friendText, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Normalize(f.Username), friendText, StringComparison.OrdinalIgnoreCase));

            if (exact != null) return exact;

            return friends.FirstOrDefault(f =>
                (!string.IsNullOrWhiteSpace(f.DisplayName) && f.DisplayName.Contains(friendText, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(f.Username) && f.Username.Contains(friendText, StringComparison.OrdinalIgnoreCase)));
        }

        private static string Normalize(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private class SendChatMessageRequest
        {
            public string Friend { get; set; }
            public string FriendId { get; set; }
            public string Text { get; set; }
        }
    }
}