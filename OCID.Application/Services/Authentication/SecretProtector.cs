using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;

namespace OCID.Application.Services.Authentication
{
    /// <summary>
    /// Chiffre et déchiffre les secrets TOTP avec AES-GCM (clé de 32 octets lue dans <c>Mfa:EncryptionKey</c>).
    /// Le chiffrement est réversible, car le serveur doit relire le secret pour calculer les codes.
    /// </summary>
    public sealed class SecretProtector(IConfiguration cfg)
    {
        private readonly byte[] _key = LoadKey(cfg);

        private static byte[] LoadKey(IConfiguration cfg)
        {
            var encodedKey = cfg["Mfa:EncryptionKey"];
            if (string.IsNullOrWhiteSpace(encodedKey))
            {
                throw new InvalidOperationException(
                    "Configuration MFA absente : définir Mfa__EncryptionKey avec une clé Base64 de 32 octets (openssl rand -base64 32).");
            }

            byte[] key;
            try
            {
                key = Convert.FromBase64String(encodedKey);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException(
                    "Configuration invalide : Mfa__EncryptionKey doit être une clé Base64 de 32 octets.", exception);
            }

            if (key.Length != 32)
            {
                throw new InvalidOperationException(
                    "Configuration invalide : Mfa__EncryptionKey doit décoder en exactement 32 octets.");
            }

            return key;
        }

        /// <summary>Chiffre un secret. Format stocké : nonce (12) + tag (16) + données, en Base64.</summary>
        public string Encrypt(byte[] plain)
        {
            byte[] nonce = RandomNumberGenerator.GetBytes(12);
            byte[] cipher = new byte[plain.Length];
            byte[] tag = new byte[16];
            using AesGcm aes = new AesGcm(_key, 16);
            aes.Encrypt(nonce, plain, cipher, tag);
            byte[] all = [.. nonce, .. tag, .. cipher];
            return Convert.ToBase64String(all);
        }

        /// <summary>Déchiffre un secret produit par <see cref="Encrypt"/>. Lève une exception si les données sont modifiées.</summary>
        public byte[] Decrypt(string stored)
        {
            byte[] all = Convert.FromBase64String(stored);
            byte[] nonce = all[..12]; var tag = all[12..28]; var cipher = all[28..];
            byte[] plain = new byte[cipher.Length];
            using AesGcm aes = new AesGcm(_key, 16);
            aes.Decrypt(nonce, cipher, tag, plain);
            return plain;
        }
    }
}