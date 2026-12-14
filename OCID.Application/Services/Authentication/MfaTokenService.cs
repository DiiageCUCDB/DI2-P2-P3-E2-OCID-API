using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace OCID.Application.Services.Authentication
{
    /// <summary>
    /// Crée et lit le « mfaToken » : un JWT court (5 min) délivré après le mot de passe,
    /// qui ne sert qu'aux étapes du 2e facteur. Il contient l'utilisateur, l'application et le but « mfa ».
    /// </summary>
    public sealed class MfaTokenService(IOptions<MfaTokenOptions> options)
    {
        private readonly SymmetricSecurityKey Key = LoadKey(options.Value);

        /// <summary>Décode la clé une seule fois, au démarrage : une clé absente ou trop courte arrête l'API.</summary>
        private static SymmetricSecurityKey LoadKey(MfaTokenOptions settings)
        {
            byte[] key;
            try
            {
                key = Convert.FromBase64String(settings.Key);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException("Jwt__Key doit être une clé Base64 (openssl rand -base64 32).", exception);
            }
            if (key.Length < 32)
                throw new InvalidOperationException("Jwt__Key doit faire au moins 32 octets (openssl rand -base64 32).");
            return new SymmetricSecurityKey(key);
        }

        /// <summary>Crée un mfaToken signé avec <c>Jwt:Key</c>, valable 5 minutes.</summary>
        public string Create(Guid userId, Guid appId) =>
            new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Claims = new Dictionary<string, object>
                {
                    ["sub"] = userId.ToString(),
                    ["app"] = appId.ToString(),
                    ["purpose"] = "mfa"
                },
                Expires = DateTime.UtcNow.AddMinutes(5),
                SigningCredentials = new(Key, SecurityAlgorithms.HmacSha256)
            });

        /// <summary>Valide le token (signature, expiration, but « mfa »). Renvoie l'utilisateur et l'application, ou null.</summary>
        public async Task<(Guid UserId, Guid AppId)?> ReadAsync(string token)
        {
            TokenValidationResult result = await new JsonWebTokenHandler().ValidateTokenAsync(token,
                new TokenValidationParameters
                {
                    IssuerSigningKey = Key,
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                });
            if (!result.IsValid || result.Claims["purpose"]?.ToString() != "mfa") return null;
            return (Guid.Parse(result.Claims["sub"].ToString()!), Guid.Parse(result.Claims["app"].ToString()!));
        }
    }
}
