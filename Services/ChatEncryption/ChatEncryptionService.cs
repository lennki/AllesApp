using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AllesApp.Services.ChatEncryption
{
    public sealed class ChatEncryptionService : IChatEncryptionService
    {
        private const int NonceSizeBytes = 12;
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IChatKeyService _keyService;

        public ChatEncryptionService(IChatKeyService keyService)
        {
            _keyService = keyService ?? throw new ArgumentNullException(nameof(keyService));
        }

        public async Task<string> EncryptAsync(Guid senderId, Guid recipientId, string recipientPublicKey, string plainText)
        {
            if (string.IsNullOrWhiteSpace(plainText))
                throw new ArgumentException("Text fehlt.", nameof(plainText));

            var nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
            var plaintext = Encoding.UTF8.GetBytes(plainText);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[16];
            var key = await DeriveKeyAsync(recipientPublicKey);
            var aad = BuildAad(senderId, recipientId);

            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, aad);

            var envelope = new ChatEncryptionEnvelope
            {
                Version = 1,
                SenderId = senderId,
                RecipientId = recipientId,
                Nonce = Convert.ToBase64String(nonce),
                Payload = Convert.ToBase64String(Combine(ciphertext, tag))
            };

            return JsonSerializer.Serialize(envelope, JsonOptions);
        }

        public string Encrypt(Guid senderId, Guid recipientId, string recipientPublicKey, string plainText)
        {
            // Fallback für Kompatibilität, ruft synchron auf
            if (string.IsNullOrWhiteSpace(plainText))
                throw new ArgumentException("Text fehlt.", nameof(plainText));

            var nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
            var plaintext = Encoding.UTF8.GetBytes(plainText);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[16];
            var key = DeriveKey(recipientPublicKey);
            var aad = BuildAad(senderId, recipientId);

            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, aad);

            var envelope = new ChatEncryptionEnvelope
            {
                Version = 1,
                SenderId = senderId,
                RecipientId = recipientId,
                Nonce = Convert.ToBase64String(nonce),
                Payload = Convert.ToBase64String(Combine(ciphertext, tag))
            };

            return JsonSerializer.Serialize(envelope, JsonOptions);
        }

        public string Decrypt(Guid senderId, Guid recipientId, string senderPublicKey, string cipherText)
        {
            if (string.IsNullOrWhiteSpace(cipherText))
                return string.Empty;

            try
            {
                if (!TryDecrypt(senderId, recipientId, senderPublicKey, cipherText, out var plaintext))
                    return cipherText;

                return plaintext;
            }
            catch
            {
                return cipherText;
            }
        }

        public async Task<string> DecryptAsync(Guid senderId, Guid recipientId, string senderPublicKey, string cipherText)
        {
            if (string.IsNullOrWhiteSpace(cipherText))
                return string.Empty;

            try
            {
                return await ExtractPlaintextAsync(senderId, recipientId, senderPublicKey, cipherText);
            }
            catch
            {
                return cipherText;
            }
        }

        private async Task<string> ExtractPlaintextAsync(Guid senderId, Guid recipientId, string senderPublicKey, string cipherText)
        {
            ChatEncryptionEnvelope? envelope;
            try
            {
                envelope = JsonSerializer.Deserialize<ChatEncryptionEnvelope>(cipherText, JsonOptions);
            }
            catch
            {
                return cipherText;
            }

            if (envelope == null || envelope.Version != 1)
                return cipherText;

            if (envelope.SenderId != senderId || envelope.RecipientId != recipientId)
                return cipherText;

            byte[] nonce;
            byte[] payload;

            try
            {
                nonce = Convert.FromBase64String(envelope.Nonce);
                payload = Convert.FromBase64String(envelope.Payload);
            }
            catch
            {
                return cipherText;
            }

            if (payload.Length < 16)
                return cipherText;

            var cipherBytes = payload[..^16];
            var tag = payload[^16..];
            var buffer = new byte[cipherBytes.Length];
            var aad = BuildAad(senderId, recipientId);
            var key = await DeriveKeyAsync(senderPublicKey);

            using var aes = new AesGcm(key, 16);
            aes.Decrypt(nonce, cipherBytes, tag, buffer, aad);
            return Encoding.UTF8.GetString(buffer);
        }

        private bool TryDecrypt(Guid senderId, Guid recipientId, string senderPublicKey, string cipherText, out string plaintext)
        {
            plaintext = string.Empty;

            ChatEncryptionEnvelope? envelope;
            try
            {
                envelope = JsonSerializer.Deserialize<ChatEncryptionEnvelope>(cipherText, JsonOptions);
            }
            catch
            {
                return false;
            }

            if (envelope == null || envelope.Version != 1)
                return false;

            if (envelope.SenderId != senderId || envelope.RecipientId != recipientId)
                return false;

            byte[] nonce;
            byte[] payload;

            try
            {
                nonce = Convert.FromBase64String(envelope.Nonce);
                payload = Convert.FromBase64String(envelope.Payload);
            }
            catch
            {
                return false;
            }

            if (payload.Length < 16)
                return false;

            var ciphertext = payload[..^16];
            var tag = payload[^16..];
            var buffer = new byte[ciphertext.Length];
            var aad = BuildAad(senderId, recipientId);
            var key = DeriveKey(senderPublicKey);

            using var aes = new AesGcm(key, 16);
            aes.Decrypt(nonce, ciphertext, tag, buffer, aad);
            plaintext = Encoding.UTF8.GetString(buffer);
            return true;
        }

        public string GetKeyFingerprint()
        {
            var hash = SHA256.HashData(Convert.FromBase64String(_keyService.GetPublicKey()));
            return Convert.ToHexString(hash[..8]);
        }

        public async Task<string> GetKeyFingerprintAsync()
        {
            var publicKey = await _keyService.GetPublicKeyAsync();
            var hash = SHA256.HashData(Convert.FromBase64String(publicKey));
            return Convert.ToHexString(hash[..8]);
        }

        private async Task<byte[]> DeriveKeyAsync(string peerPublicKey)
        {
            var privateKey = await _keyService.GetPrivateKeyAsync();
            using var local = ImportPrivateKey(privateKey);
            using var peer = ECDiffieHellman.Create();
            peer.ImportSubjectPublicKeyInfo(Convert.FromBase64String(peerPublicKey), out _);
            return local.DeriveKeyFromHash(peer.PublicKey, HashAlgorithmName.SHA256, null, null);
        }

        private byte[] DeriveKey(string peerPublicKey)
        {
            using var local = ImportPrivateKey(_keyService.GetPrivateKey());
            using var peer = ECDiffieHellman.Create();
            peer.ImportSubjectPublicKeyInfo(Convert.FromBase64String(peerPublicKey), out _);
            return local.DeriveKeyFromHash(peer.PublicKey, HashAlgorithmName.SHA256, null, null);
        }

        private static ECDiffieHellman ImportPrivateKey(string privateKey)
        {
            var bytes = Convert.FromBase64String(privateKey);
            var ecdh = ECDiffieHellman.Create();
            ecdh.ImportPkcs8PrivateKey(bytes, out _);
            return ecdh;
        }

        private static byte[] BuildAad(Guid senderId, Guid recipientId)
        {
            var sender = senderId.ToByteArray();
            var recipient = recipientId.ToByteArray();
            var aad = new byte[sender.Length + recipient.Length];
            Buffer.BlockCopy(sender, 0, aad, 0, sender.Length);
            Buffer.BlockCopy(recipient, 0, aad, sender.Length, recipient.Length);
            return aad;
        }

        private static byte[] Combine(byte[] left, byte[] right)
        {
            var result = new byte[left.Length + right.Length];
            Buffer.BlockCopy(left, 0, result, 0, left.Length);
            Buffer.BlockCopy(right, 0, result, left.Length, right.Length);
            return result;
        }
    }
}
