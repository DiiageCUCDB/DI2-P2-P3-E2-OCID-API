using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace OCID.Application.Services.Authentication
{
    /// <summary>
    /// Crée et lit le « mfaToken » : un JWT court (5 min) délivré après le mot de passe,
    /// qui ne sert qu'aux étapes du 2e facteur. Il contient l'utilisateur, l'application et le but « mfa ».
    /// </summary>
    public sealed class MfaTokenService(IConfiguration cfg)
    {
        private SymmetricSecurityKey Key
        {
            get
            {
                var v = cfg["Jwt:Key"];
                Console.WriteLine($"len={v?.Length} valid={v is not null && Convert.TryFromBase64String(v, new byte[100], out _)} first={(int?)v?[0]} last={(int?)v?[^1]}");
                return new(Convert.FromBase64String(v!));
            }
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
