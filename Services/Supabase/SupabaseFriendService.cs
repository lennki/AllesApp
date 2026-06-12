using AllesApp.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace AllesApp.Services.Supabase
{
    public class SupabaseFriendService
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
