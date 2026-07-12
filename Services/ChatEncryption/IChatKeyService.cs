using System;
using System.Threading.Tasks;

namespace AllesApp.Services.ChatEncryption
{
    public interface IChatKeyService
    {
        string GetPublicKey();
        string GetPrivateKey();
        bool HasKeyMaterial();
        Task<string> GetPublicKeyAsync();
        Task<string> GetPrivateKeyAsync();
        Task<bool> HasKeyMaterialAsync();
    }
}
