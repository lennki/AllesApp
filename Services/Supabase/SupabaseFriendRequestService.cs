using AllesApp.Models;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;

namespace AllesApp.Services.Supabase
{
    public class SupabaseFriendRequestService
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
    }
}
