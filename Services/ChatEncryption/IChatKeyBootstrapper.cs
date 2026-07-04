using System.Threading.Tasks;

namespace AllesApp.Services.ChatEncryption
{
    public interface IChatKeyBootstrapper
    {
        Task EnsureChatKeyAsync();
    }
}
