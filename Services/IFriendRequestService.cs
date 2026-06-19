using AllesApp.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace AllesApp.Services
{
    public interface IFriendRequestService
    {
        Task SendRequestAsync(Guid senderId, Guid receiverId);

        Task<List<FriendRequest>>
        GetIncomingRequestsAsync(Guid userId);

        Task AcceptRequestAsync(Guid requestId);

        Task RejectRequestAsync(Guid requestId);

        public Task<FriendRequest> UpdateAsync(Guid id, FriendRequest request);

        public Task<FriendRequest> AddAsync(FriendRequest request);
        public Task DeleteAsync(Guid id);
        public Task<IEnumerable<FriendRequest>> GetAllAsync();
    }
}
