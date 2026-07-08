using AllesApp.Models;
using AllesApp.Services;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Linq;
using System.Text.Json;

namespace AllesApp.Services.Supabase
{
    public class SupabaseFriendRequestService : IFriendRequestService
    {
        private readonly SupabaseRepository<FriendRequest> _repo;
        private readonly SupabaseUserProfileService _userProfileService;
        private readonly SupabaseClient _client;

        public SupabaseFriendRequestService(
            SupabaseClient client,
            SupabaseUserProfileService userProfileService)
        {
            _repo =
                new SupabaseRepository<FriendRequest>(
                    client,
                    "friend_requests",
                    "id");
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _userProfileService = userProfileService ?? throw new ArgumentNullException(nameof(userProfileService));
        }

        public async Task<IEnumerable<FriendRequest>>
            GetAllAsync()
        {
            var all = await _repo.GetAllAsync();
            return await EnrichWithNamesAsync(all);
        }

        public async Task<FriendRequest>
            GetAsync(Guid id)
        {
            var request = await _repo.GetAsync(id);
            if (request == null) return null;
            return (await EnrichWithNamesAsync(new[] { request })).FirstOrDefault();
        }

        public async Task<FriendRequest>
            AddAsync(FriendRequest request)
        {
            var created = await _repo.AddAsync(request);
            return created == null ? null : (await EnrichWithNamesAsync(new[] { created })).FirstOrDefault();
        }

        public async Task<FriendRequest>
            UpdateAsync(Guid id,
                        FriendRequest request)
        {
            var payload = new Dictionary<string, object>();
            if (!string.IsNullOrWhiteSpace(request?.Status))
            {
                payload["status"] = request.Status;
            }

            if (request?.SenderId != Guid.Empty)
            {
                payload["sender_id"] = request.SenderId;
            }

            if (request?.ReceiverId != Guid.Empty)
            {
                payload["receiver_id"] = request.ReceiverId;
            }

            if (request?.CreatedAt != default)
            {
                payload["created_at"] = request.CreatedAt;
            }

            var resp = await _client.Http.PatchAsJsonAsync($"/rest/v1/friend_requests?id=eq.{id}&select=*", payload);
            var json = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Supabase PATCH failed {resp.StatusCode}: {json}");
            }

            var updated = JsonSerializer.Deserialize<List<FriendRequest>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var result = updated?.FirstOrDefault();
            return result == null ? null : (await EnrichWithNamesAsync(new[] { result })).FirstOrDefault();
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
            var incoming = all.Where(r => r.ReceiverId == userId && r.Status == "pending").ToList();
            return await EnrichWithNamesAsync(incoming);
        }

        public Task AcceptRequestAsync(Guid requestId)
            => UpdateAsync(requestId, new FriendRequest { Id = requestId, Status = "accepted" });

        public Task RejectRequestAsync(Guid requestId)
            => UpdateAsync(requestId, new FriendRequest { Id = requestId, Status = "rejected" });

        private async Task<List<FriendRequest>> EnrichWithNamesAsync(IEnumerable<FriendRequest> requests)
        {
            var result = new List<FriendRequest>();
            foreach (var request in requests ?? Enumerable.Empty<FriendRequest>())
            {
                var enriched = request;
                if (request.SenderId != Guid.Empty)
                {
                    var senderProfile = await _userProfileService.GetAsync(request.SenderId);
                    enriched.SenderName = senderProfile?.DisplayName ?? senderProfile?.Username ?? request.SenderId.ToString();
                }

                if (request.ReceiverId != Guid.Empty)
                {
                    var receiverProfile = await _userProfileService.GetAsync(request.ReceiverId);
                    enriched.ReceiverName = receiverProfile?.DisplayName ?? receiverProfile?.Username ?? request.ReceiverId.ToString();
                }

                result.Add(enriched);
            }

            return result;
        }
    }
}
