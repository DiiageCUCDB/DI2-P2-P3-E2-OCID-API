using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using OCID.Application.Services.Authentication;
using System.Security.Cryptography;

namespace OCID.Application.Tests.Authentication
{
    public class SecretProtectorTests
    {
        [Fact]
        public void Constructor_WhenEncryptionKeyIsMissing_ThrowsActionableConfigurationError()
        {
            var configuration = new TestConfiguration(null);

            var exception = Assert.Throws<InvalidOperationException>(() =>
            {
                _ = new SecretProtector(configuration);
            });

            Assert.Contains("Mfa__EncryptionKey", exception.Message);
        }

        [Fact]
        public void EncryptAndDecrypt_WithValidKey_ReturnsOriginalSecret()
        {
            var key = RandomNumberGenerator.GetBytes(32);
            var configuration = new TestConfiguration(Convert.ToBase64String(key));
            var protector = new SecretProtector(configuration);
            var secret = RandomNumberGenerator.GetBytes(20);

            var encrypted = protector.Encrypt(secret);

            Assert.Equal(secret, protector.Decrypt(encrypted));
        }

        [Fact]
        public void Constructor_WhenDecodedKeyIsNot32Bytes_ThrowsConfigurationError()
        {
            var configuration = new TestConfiguration(Convert.ToBase64String(new byte[16]));

            Assert.Throws<InvalidOperationException>(() =>
            {
                _ = new SecretProtector(configuration);
            });
        }

        private sealed class TestConfiguration(string? encryptionKey) : IConfiguration
        {
            public string? this[string key]
            {
                get => key == "Mfa:EncryptionKey" ? encryptionKey : null;
                set => throw new NotSupportedException();
            }

            public IEnumerable<IConfigurationSection> GetChildren() => [];

            public IChangeToken GetReloadToken() => throw new NotSupportedException();

            public IConfigurationSection GetSection(string key) => throw new NotSupportedException();
        }
    }
}