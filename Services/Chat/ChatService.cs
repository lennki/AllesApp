using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Supabase;

namespace AllesApp.Services.Chat
{
    public class ChatService
    {
        private readonly SupabaseRepository<ChatMessage>? _repo;
        private readonly List<ChatMessage> _localStore = new();

        public ChatService(SupabaseRepository<ChatMessage>? repo = null)
        {
            _repo = repo;
        }

        public async Task<IEnumerable<ChatMessage>> GetAllAsync()
        {
            if (_repo != null)
            {
                return await _repo.GetAllAsync();
            }

            return await Task.FromResult(_localStore.AsEnumerable());
        }

        public async Task<IEnumerable<ChatMessage>> GetConversationAsync(Guid userA, Guid userB)
        {
            var messages = await GetAllAsync();

            return messages
                .Where(m =>
                    (m.SenderId == userA && m.RecipientUserId == userB) ||
                    (m.SenderId == userB && m.RecipientUserId == userA))
                .OrderBy(m => m.SentAt)
                .ToList();
        }

        public async Task<ChatMessage> SendMessageAsync(ChatMessage msg)
        {
            if (msg.SenderId == Guid.Empty) throw new ArgumentException("SenderId fehlt.");
            if (msg.RecipientUserId == Guid.Empty) throw new ArgumentException("RecipientUserId fehlt.");
            if (string.IsNullOrWhiteSpace(msg.Text)) throw new ArgumentException("Text fehlt.");

            if (_repo != null)
            {
                return await _repo.AddAsync(msg);
            }

            msg.Id = Guid.NewGuid();
            _localStore.Add(msg);
            return await Task.FromResult(msg);
        }
        public async Task<IEnumerable<ChatMessage>> GetUnreadMessagesAsync(Guid userId)
        {
            var messages = await GetAllAsync();

            return messages
                .Where(m =>
                    m.RecipientUserId == userId &&
                    m.ReadAt == null)
                .OrderByDescending(m => m.SentAt)
                .ToList();
        }
    }
}