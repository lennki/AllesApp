using AllesApp.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace AllesApp.Services
{
    public interface IFriendService
    {
        Task<List<UserProfile>> GetFriendsAsync(Guid userId);

        Task AddFriendAsync(Guid userId, Guid friendId);
        Task RemoveFriendAsync(Guid userId, Guid friendId);
        public Task<IEnumerable<Friend>> GetAllAsync();
        public Task<Friend> AddAsync(Friend friend);
    }
}
