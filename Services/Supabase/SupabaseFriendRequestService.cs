using AllesApp.Models;
using AllesApp.Services;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Linq;

namespace AllesApp.Services.Supabase
{
    public class SupabaseFriendRequestService : IFriendRequestService
    {
        private readonly SupabaseRepository<FriendRequest> _repo;

        public SupabaseFriendRequestService(
            SupabaseClient client)
        {
            _repo =
                new SupabaseRepository<FriendRequest>(
                    client,
                    "friend_requests",
                    "id");
        }

        public Task<IEnumerable<FriendRequest>>
            GetAllAsync()
        {
            return _repo.GetAllAsync();
        }

        public Task<FriendRequest>
            GetAsync(Guid id)
        {
            return _repo.GetAsync(id);
        }

        public Task<FriendRequest>
            AddAsync(FriendRequest request)
        {
            return _repo.AddAsync(request);
        }

        public Task<FriendRequest>
            UpdateAsync(Guid id,
                        FriendRequest request)
        {
            return _repo.UpdateAsync(id, request);
        }

        public Task DeleteAsync(Guid id)
        {
            return _repo.DeleteAsync(id);
        }

        public Task SendRequestAsync(Guid senderId, Guid receiverId)
            => AddAsync(new FriendRequest { SenderId = senderId, ReceiverId = receiverId, Status = "pending" });

        public async Task<List<FriendRequest>> GetIncomingRequestsAsync(Guid userId)
        {
            var all = await _repo.GetAllAsync();
            return all.Where(r => r.ReceiverId == userId && r.Status == "pending").ToList();
        }

        public Task AcceptRequestAsync(Guid requestId)
            => UpdateAsync(requestId, new FriendRequest { Id = requestId, Status = "accepted" });

        public Task RejectRequestAsync(Guid requestId)
            => UpdateAsync(requestId, new FriendRequest { Id = requestId, Status = "rejected" });
    }
}
