using System.Threading.Tasks;
using AllesApp.Services.ChatEncryption;
using AllesApp.Services.Supabase;

namespace AllesApp.Services
{
    public class LoginService : ILoginService
    {
        private readonly SupabaseAuthService _authService;
        private readonly IChatKeyBootstrapper _chatKeyBootstrapper;

        public LoginService(SupabaseAuthService authService, IChatKeyBootstrapper chatKeyBootstrapper)
        {
            _authService = authService;
            _chatKeyBootstrapper = chatKeyBootstrapper;
        }

        public async Task<bool> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return false;

            try
            {
                var auth = await _authService.SignInAsync(username, password);
                if (auth == null)
                    return false;

                _ = Task.Run(() => _chatKeyBootstrapper.EnsureChatKeyAsync());
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
