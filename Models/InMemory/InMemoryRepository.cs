using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AllesApp.Models.InMemory
{
    public class InMemoryRepository<T> where T : AllesApp.Models.Entity
    {
        private readonly ConcurrentDictionary<Guid, T> _store = new();

        public Task<T> GetAsync(Guid id) => Task.FromResult(_store.TryGetValue(id, out var v) ? v : null);

        public Task<IEnumerable<T>> GetAllAsync() => Task.FromResult<IEnumerable<T>>(_store.Values.ToList());

        public Task<T> AddAsync(T item)
        {
            item.Id = item.Id == Guid.Empty ? Guid.NewGuid() : item.Id;
            item.CreatedAt = DateTime.UtcNow;
            _store[item.Id] = item;
            return Task.FromResult(item);
        }

        public Task<T> UpdateAsync(T item)
        {
            if (!_store.ContainsKey(item.Id)) throw new KeyNotFoundException();
            item.UpdatedAt = DateTime.UtcNow;
            _store[item.Id] = item;
            return Task.FromResult(item);
        }

        public Task DeleteAsync(Guid id)
        {
            _store.TryRemove(id, out _);
            return Task.CompletedTask;
        }
    }

}
