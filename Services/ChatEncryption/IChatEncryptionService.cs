using System;
using System.Threading.Tasks;

namespace AllesApp.Services.ChatEncryption
{
    public interface IChatEncryptionService
    {
        string Encrypt(Guid senderId, Guid recipientId, string recipientPublicKey, string plainText);
        Task<string> EncryptAsync(Guid senderId, Guid recipientId, string recipientPublicKey, string plainText);
        string Decrypt(Guid senderId, Guid recipientId, string senderPublicKey, string cipherText);
        Task<string> DecryptAsync(Guid senderId, Guid recipientId, string senderPublicKey, string cipherText);
        string GetKeyFingerprint();
        Task<string> GetKeyFingerprintAsync();
    }
}
