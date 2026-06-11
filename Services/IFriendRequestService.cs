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
    }
}
