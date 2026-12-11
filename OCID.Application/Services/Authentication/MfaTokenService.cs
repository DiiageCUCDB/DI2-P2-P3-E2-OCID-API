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
        private SymmetricSecurityKey Key => new(Convert.FromBase64String(cfg["Jwt:Key"]!));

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
