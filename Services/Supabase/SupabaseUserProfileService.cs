using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AllesApp.Models;

namespace AllesApp.Services.Supabase
{
    public class SupabaseUserProfileService
    {
        private readonly SupabaseRepository<UserProfile> _repo;

        public SupabaseUserProfileService(SupabaseClient client)
        {
            // user_profiles uses user_id as PK column
            _repo = new SupabaseRepository<UserProfile>(client, "user_profiles", "user_id");
        }

        public Task<IEnumerable<UserProfile>> GetAllAsync() => _repo.GetAllAsync();

        public Task<UserProfile> GetAsync(Guid userId) => _repo.GetAsync(userId);

        public Task<UserProfile> AddAsync(UserProfile profile) => _repo.AddAsync(profile);

        public Task<UserProfile> UpdateAsync(Guid userId, UserProfile profile) => _repo.UpdateAsync(userId, profile);

        public Task DeleteAsync(Guid userId) => _repo.DeleteAsync(userId);
    }
}
