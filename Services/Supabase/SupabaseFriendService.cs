using AllesApp.Models;
using AllesApp.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AllesApp.Services.Supabase
{
    public class SupabaseFriendService : IFriendService
    {
        private readonly SupabaseRepository<Friend> _repo;

        public SupabaseFriendService(
            SupabaseClient client)
        {
            _repo =
                new SupabaseRepository<Friend>(
                    client,
                    "friends",
                    "id");
        }

        public Task<IEnumerable<Friend>>
            GetAllAsync()
        {
            return _repo.GetAllAsync();
        }

        public async Task<List<UserProfile>> GetFriendsAsync(Guid userId)
        {
            var all = await _repo.GetAllAsync();

            return all
                .Where(f => f.UserId == userId || f.FriendId == userId)
                .Select(f => f.UserId == userId ? f.FriendId : f.UserId)
                .Distinct()
                .Select(id => new UserProfile { UserId = id })
                .ToList();
        }

        public Task AddFriendAsync(Guid userId, Guid friendId)
            => _repo.AddAsync(new Friend { UserId = userId, FriendId = friendId });

        public async Task RemoveFriendAsync(Guid userId, Guid friendId)
        {
            var all = await _repo.GetAllAsync();
            var relation = all.FirstOrDefault(f =>
                (f.UserId == userId && f.FriendId == friendId) ||
                (f.UserId == friendId && f.FriendId == userId));

            if (relation != null)
            {
                await _repo.DeleteAsync(relation.Id);
            }
        }

        public Task<Friend>
            AddAsync(Friend friend)
        {
            return _repo.AddAsync(friend);
        }

        public Task DeleteAsync(Guid id)
        {
            return _repo.DeleteAsync(id);
        }
    }
}
