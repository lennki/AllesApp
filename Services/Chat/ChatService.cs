using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.ChatEncryption;
using AllesApp.Services.Supabase;

namespace AllesApp.Services.Chat
{
    public class ChatService
    {
        private readonly SupabaseRepository<ChatMessage>? _repo;
        private readonly IChatEncryptionService? _encryptionService;
        private readonly List<ChatMessage> _localStore = new();

        public ChatService(
            SupabaseRepository<ChatMessage>? repo = null,
            IChatEncryptionService? encryptionService = null)
        {
            _repo = repo;
            _encryptionService = encryptionService;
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
                var recipientPublicKey = msg.SenderId == userA ? userBPublicKey : userAPublicKey;

                // Falls der Sender keinen öffentlichen Schlüssel hat (Systembenutzer wie KI),
                // verwenden wir den öffentlichen Schlüssel des Empfängers, da die Nachricht
                // mit diesem Schlüssel verschlüsselt wurde.
                if (string.IsNullOrWhiteSpace(senderPublicKey) && !string.IsNullOrWhiteSpace(recipientPublicKey))
                {
                    senderPublicKey = recipientPublicKey;
                }

                if (string.IsNullOrWhiteSpace(senderPublicKey))
                {
                    decryptedMessages.Add(CopyWithText(msg, msg.Text));
                    continue;
                }

                try
                {
                    // Versuche zu entschlüsseln
                    var decryptedText = await _encryptionService.DecryptAsync(msg.SenderId, msg.RecipientUserId, senderPublicKey, msg.Text);

                    // Überprüfe, ob die Entschlüsselung tatsächlich erfolgt ist
                    // oder ob wir den verschlüsselten Text zurückbekommen haben
                    if (IsEncryptedJsonEnvelope(decryptedText) && decryptedText == msg.Text)
                    {
                        // Entschlüsselung ist fehlgeschlagen und wir haben das verschlüsselte JSON zurückbekommen
                        // Das bedeutet, die Nachricht wurde mit einem anderen Schlüssel verschlüsselt
                        decryptedMessages.Add(CopyWithText(msg, "[Nachricht kann nicht entschlüsselt werden - Schlüssel nicht verfügbar]"));
                    }
                    else
                    {
                        // Erfolgreich entschlüsselt oder es war nie verschlüsselt
                        decryptedMessages.Add(CopyWithText(msg, decryptedText));
                    }
                }
                catch
                {
                    // Wenn etwas schiefgeht, zeige das Original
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

        private static bool IsEncryptedJsonEnvelope(string text)
        {
            // Überprüfe, ob der Text das verschlüsselte Envelope-Format hat
            // {"v":1,"sender":"...","recipient":"...","nonce":"...","payload":"..."}
            if (string.IsNullOrWhiteSpace(text) || !text.StartsWith("{"))
                return false;

            try
            {
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;

                // Überprüfe, ob das JSON die Encryption-Envelope-Struktur hat
                return root.TryGetProperty("v", out _) &&
                       root.TryGetProperty("sender", out _) &&
                       root.TryGetProperty("recipient", out _) &&
                       root.TryGetProperty("nonce", out _) &&
                       root.TryGetProperty("payload", out _);
            }
            catch
            {
                return false;
            }
        }
    }
}
