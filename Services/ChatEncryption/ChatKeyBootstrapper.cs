using System;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Supabase;

namespace AllesApp.Services.ChatEncryption
{
    public sealed class ChatKeyBootstrapper : IChatKeyBootstrapper
    {
        private readonly SupabaseAuthService _authService;
        private readonly SupabaseUserProfileService _profileService;
        private readonly IChatKeyService _chatKeyService;

        public ChatKeyBootstrapper(
            SupabaseAuthService authService,
            SupabaseUserProfileService profileService,
            IChatKeyService chatKeyService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _profileService = profileService ?? throw new ArgumentNullException(nameof(profileService));
            _chatKeyService = chatKeyService ?? throw new ArgumentNullException(nameof(chatKeyService));
        }

        public async Task EnsureChatKeyAsync()
        {
            var userIdText = await _authService.GetCurrentUserIdAsync();
            if (!Guid.TryParse(userIdText, out var userId))
                return;

            var publicKey = await _chatKeyService.GetPublicKeyAsync();
            if (string.IsNullOrWhiteSpace(publicKey))
                return;

            UserProfile? profile = null;
            try
            {
                profile = await _profileService.GetAsync(userId);
            }
            catch
            {
            }

            if (profile == null)
            {
                profile = new UserProfile
                {
                    UserId = userId,
                    Username = $"user{userId:N}",
                    DisplayName = string.Empty,
                    Email = string.Empty,
                    ChatPublicKey = publicKey,
                    IsLocalOnly = false
                };

                try
                {
                    await _profileService.AddAsync(profile);
                }
                catch
                {
                }

                return;
            }

            if (string.Equals(profile.ChatPublicKey, publicKey, StringComparison.Ordinal))
                return;

            profile.ChatPublicKey = publicKey;

            try
            {
                await _profileService.UpdateAsync(userId, profile);
            }
            catch
            {
            }
        }
    }
}
