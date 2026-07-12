using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.ChatEncryption;
using AllesApp.Services.Supabase;

namespace AllesApp.Services.Chat
{
    public class ChatService
    {
        private readonly SupabaseRepository<ChatMessage>? _repo;
        private readonly IChatEncryptionService _encryptionService;
        private readonly SupabaseUserProfileService _profileService;
        private readonly List<ChatMessage> _localStore = new();

        public ChatService(
            SupabaseRepository<ChatMessage>? repo,
            IChatEncryptionService encryptionService,
            SupabaseUserProfileService profileService)
        {
            _repo = repo;
            _encryptionService = encryptionService;
            _profileService = profileService;
        }

        public async Task<IEnumerable<ChatMessage>> GetAllAsync()
        {
            if (_repo != null)
            {
                return await _repo.GetAllAsync();
            }

            return await Task.FromResult(_localStore.AsEnumerable());
        }

        public async Task<IEnumerable<ChatMessage>> GetConversationAsync(Guid userA, Guid userB, string? userAPublicKey = null, string? userBPublicKey = null)
        {
            var messages = await GetAllAsync();
            var conversation = messages
                .Where(m =>
                    (m.SenderId == userA && m.RecipientUserId == userB) ||
                    (m.SenderId == userB && m.RecipientUserId == userA))
                .OrderBy(m => m.SentAt)
                .ToList();

            if (_encryptionService == null || (string.IsNullOrWhiteSpace(userAPublicKey) && string.IsNullOrWhiteSpace(userBPublicKey)))
            {
                return conversation.Select(m => CopyWithText(m, m.Text)).ToList();
            }

            var decryptedMessages = new List<ChatMessage>();
            foreach (var msg in conversation)
            {
                var senderPublicKey = msg.SenderId == userA ? userAPublicKey : userBPublicKey;

                if (string.IsNullOrWhiteSpace(senderPublicKey))
                {
                    decryptedMessages.Add(CopyWithText(msg, msg.Text));
                    continue;
                }

                try
                {
                    var decryptedText = await _encryptionService.DecryptAsync(msg.SenderId, msg.RecipientUserId, senderPublicKey, msg.Text);
                    decryptedMessages.Add(CopyWithText(msg, decryptedText));
                }
                catch
                {
                    // Wenn Entschlüsselung fehlschlägt, zeige das Original
                    decryptedMessages.Add(CopyWithText(msg, msg.Text));
                }
            }

            return decryptedMessages;
        }

        public async Task<ChatMessage> SendMessageAsync(ChatMessage msg, string recipientPublicKey)
        {
            if (msg.SenderId == Guid.Empty) throw new ArgumentException("SenderId fehlt.");
            if (msg.RecipientUserId == Guid.Empty) throw new ArgumentException("RecipientUserId fehlt.");
            if (string.IsNullOrWhiteSpace(msg.Text)) throw new ArgumentException("Text fehlt.");
            if (string.IsNullOrWhiteSpace(recipientPublicKey)) throw new InvalidOperationException("Kein öffentlicher Schlüssel für den Empfänger vorhanden.");

            var persisted = Copy(msg);

            if (_encryptionService != null)
            {
                persisted.Text = await _encryptionService.EncryptAsync(msg.SenderId, msg.RecipientUserId, recipientPublicKey, msg.Text);
            }

            if (_repo != null)
            {
                var saved = await _repo.AddAsync(persisted);
                return CopyWithText(saved, msg.Text);
            }

            persisted.Id = Guid.NewGuid();
            _localStore.Add(persisted);
            return CopyWithText(persisted, msg.Text);
        }

        private static ChatMessage Copy(ChatMessage msg)
        {
            return new ChatMessage
            {
                Id = msg.Id,
                SenderId = msg.SenderId,
                RecipientUserId = msg.RecipientUserId,
                Text = msg.Text,
                SentAt = msg.SentAt,
                ReadAt = msg.ReadAt,
                AttachmentId = msg.AttachmentId
            };
        }

        private static ChatMessage CopyWithText(ChatMessage msg, string text)
        {
            var copy = Copy(msg);
            copy.Text = text;
            return copy;
        }
        public async Task<IEnumerable<ChatMessage>> GetUnreadMessagesAsync(Guid userId)
        {
            var messages = await GetAllAsync();

            var unreadMessages = messages
                .Where(m =>
                    m.RecipientUserId == userId &&
                    m.ReadAt == null)
                .OrderByDescending(m => m.SentAt)
                .Take(3)
                .ToList();

            var decryptedMessages = new List<ChatMessage>();
            foreach (var message in unreadMessages)
            {
                var text = message.Text;
                var senderName = "Unbekannt";

                Debug.WriteLine($"EncryptionService: {_encryptionService != null}");
                Debug.WriteLine($"ProfileService: {_profileService != null}");

                if (_profileService != null)
                {
                    try
                    {
                        var senderProfile =
                            await _profileService.GetAsync(message.SenderId);

                        if (senderProfile != null)
                        {
                            senderName = senderProfile.DisplayName ?? senderProfile.Username ?? "Unbekannt";

                            // Entschlüsselung nur wenn Encryption Service verfügbar
                            if (_encryptionService != null &&
                               !string.IsNullOrWhiteSpace(senderProfile.ChatPublicKey))
                            {
                                try
                                {
                                    text =
                                        await _encryptionService.DecryptAsync(
                                            message.SenderId,
                                            message.RecipientUserId,
                                            senderProfile.ChatPublicKey,
                                            message.Text
                                        );
                                }
                                catch
                                {
                                    text = message.Text;
                                }
                            }
                        }
                    }
                    catch
                    {
                        text = message.Text;
                    }
                }

                var decryptedMessage = CopyWithText(message, text);
                decryptedMessage.SenderDisplayName = senderName;
                decryptedMessages.Add(decryptedMessage);
            }
            return decryptedMessages;
        }
    }
}
