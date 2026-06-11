using AllesApp.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace AllesApp.Services
{
    internal interface IFriendService
    {
        Task<List<UserProfile>>
        GetFriendsAsync(Guid userId);

        Task AddFriendAsync(Guid userId, Guid friendId);

        Task RemoveFriendAsync(Guid userId, Guid friendId);
    }
}
