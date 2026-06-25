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

        public event EventHandler<ChatMessage>? MessageReceived;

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

        public async Task<ChatMessage> SendMessageAsync(ChatMessage msg)
        {
            if (_repo != null)
            {
                var created = await _repo.AddAsync(msg);
                OnMessageReceived(created);
                return created;
            }

            msg.Id = Guid.NewGuid();
            _localStore.Add(msg);
            OnMessageReceived(msg);
            return await Task.FromResult(msg);
        }

        protected virtual void OnMessageReceived(ChatMessage msg)
        {
            try { MessageReceived?.Invoke(this, msg); } catch { }
        }
    }
}
