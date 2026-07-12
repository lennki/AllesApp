using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace AllesApp.Services.ChatEncryption
{
    public sealed class ChatKeyService : IChatKeyService
    {
        private const string PrivateStorageKey = "AllesApp.ChatEncryption.private";
        private const string PublicStorageKey = "AllesApp.ChatEncryption.public";

        private readonly ChatEncryptionSettings _settings;
        private string? _cachedPrivateKey;
        private string? _cachedPublicKey;
        private Task<string>? _privateKeyTask;
        private Task<string>? _publicKeyTask;

        public ChatKeyService(ChatEncryptionSettings settings, object? authService = null)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public async Task<string> GetPublicKeyAsync()
        {
            if (!string.IsNullOrWhiteSpace(_cachedPublicKey))
                return _cachedPublicKey;

            _publicKeyTask ??= LoadOrCreatePublicKeyAsync();
            _cachedPublicKey = await _publicKeyTask;
            return _cachedPublicKey;
        }

        public async Task<string> GetPrivateKeyAsync()
        {
            if (!string.IsNullOrWhiteSpace(_cachedPrivateKey))
                return _cachedPrivateKey;

            _privateKeyTask ??= LoadOrCreatePrivateKeyAsync();
            _cachedPrivateKey = await _privateKeyTask;
            return _cachedPrivateKey;
        }

        public string GetPublicKey()
        {
            if (!string.IsNullOrWhiteSpace(_cachedPublicKey))
                return _cachedPublicKey;
            throw new InvalidOperationException("Keys nicht initialisiert. Verwende GetPublicKeyAsync().");
        }

        public string GetPrivateKey()
        {
            if (!string.IsNullOrWhiteSpace(_cachedPrivateKey))
                return _cachedPrivateKey;
            throw new InvalidOperationException("Keys nicht initialisiert. Verwende GetPrivateKeyAsync().");
        }

        public async Task<bool> HasKeyMaterialAsync()
        {
            var privateKey = await GetPrivateKeyAsync();
            var publicKey = await GetPublicKeyAsync();
            return !string.IsNullOrWhiteSpace(privateKey) && !string.IsNullOrWhiteSpace(publicKey);
        }

        public bool HasKeyMaterial()
        {
            return !string.IsNullOrWhiteSpace(_cachedPrivateKey) && !string.IsNullOrWhiteSpace(_cachedPublicKey);
        }

        private async Task<string> LoadOrCreatePrivateKeyAsync()
        {
            var existing = await ReadSecureStringAsync(PrivateStorageKey);
            if (!string.IsNullOrWhiteSpace(existing))
                return existing;

            using var ecdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
            var exported = ecdh.ExportPkcs8PrivateKey();
            var privateKey = Convert.ToBase64String(exported);
            await WriteSecureStringAsync(PrivateStorageKey, privateKey);
            return privateKey;
        }

        private async Task<string> LoadOrCreatePublicKeyAsync()
        {
            var existing = await ReadSecureStringAsync(PublicStorageKey);
            if (!string.IsNullOrWhiteSpace(existing))
                return existing;

            var privateKey = await GetPrivateKeyAsync();
            using var ecdh = ImportPrivateKey(privateKey);
            var exported = ecdh.ExportSubjectPublicKeyInfo();
            var publicKey = Convert.ToBase64String(exported);
            await WriteSecureStringAsync(PublicStorageKey, publicKey);
            return publicKey;
        }

        private static ECDiffieHellman ImportPrivateKey(string privateKey)
        {
            var bytes = Convert.FromBase64String(privateKey);
            var ecdh = ECDiffieHellman.Create();
            ecdh.ImportPkcs8PrivateKey(bytes, out _);
            return ecdh;
        }

        private static async Task<string?> ReadSecureStringAsync(string key)
        {
            try
            {
                return await SecureStorage.Default.GetAsync(key);
            }
            catch
            {
                return null;
            }
        }

        private static async Task WriteSecureStringAsync(string key, string value)
        {
            try
            {
                await SecureStorage.Default.SetAsync(key, value);
            }
            catch
            {
            }
        }
    }
}
