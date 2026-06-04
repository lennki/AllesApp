using System.Threading.Tasks;
using AllesApp.Services.Supabase;

namespace AllesApp.Services
{
    public class LoginService : ILoginService
    {
        private readonly SupabaseAuthService _authService;

        public LoginService(SupabaseAuthService authService)
        {
            _authService = authService;
        }

        public async Task<bool> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return false;

            try
            {
                var auth = await _authService.SignInAsync(username, password);
                return auth != null;
            }
            catch
            {
                return false;
            }
        }
    }
}