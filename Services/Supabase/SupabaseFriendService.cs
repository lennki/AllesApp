using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using AllesApp.Models;

namespace AllesApp.Services.Supabase
{
    public class SupabaseFriendService
    {
        private readonly SupabaseRepository<FriendLink> _friendsRepo;
        private readonly SupabaseUserProfileService _profileService;

        public SupabaseFriendService(SupabaseClient client)
        {
            _friendsRepo = new SupabaseRepository<FriendLink>(client, "friends");
            _profileService = new SupabaseUserProfileService(client);
        }

        public async Task<IEnumerable<UserProfile>> GetFriendsAsync(Guid currentUserId)
        {
            var allLinks = await _friendsRepo.GetAllAsync();
            Debug.WriteLine($"currentUserId: {currentUserId}");
            Debug.WriteLine(allLinks.Count());
            var friendIds = allLinks
                .Where(x => x.UserId == currentUserId || x.FriendId == currentUserId)
                .Select(x => x.UserId == currentUserId ? x.FriendId : x.UserId)
                .Where(id => id != Guid.Empty && id != currentUserId)
                .Distinct()
                .ToList();

            foreach (var friendId in friendIds)
            {
                Debug.WriteLine($"friendId: {friendId}");
            }

            var result = new List<UserProfile>();

            foreach (var friendId in friendIds)
            {
                try
                {
                    var profile = await _profileService.GetAsync(friendId);
                    if (profile != null)
                        result.Add(profile);
                }
                catch
                {
                }
            }

            return result
                .OrderBy(x => x.DisplayName ?? x.Username ?? x.UserId.ToString())
                .ToList();
        }
    }
}
