using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OCID.Domain.Dto.Auth;

namespace OCID.Infrastructure.Security;

public static class JwtTokenHelper
{
    private const int MinimumSecretSize = 32;

    public static string CreateToken(JwtTokenPayloadDto payload, string secret)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (string.IsNullOrWhiteSpace(payload.Issuer))
            throw new ArgumentException("Issuer is required.", nameof(payload));
        if (string.IsNullOrWhiteSpace(payload.Audience))
            throw new ArgumentException("Audience is required.", nameof(payload));
        if (string.IsNullOrWhiteSpace(payload.Subject))
            throw new ArgumentException("Subject is required.", nameof(payload));
        if (string.IsNullOrEmpty(secret))
            throw new ArgumentException("Signing secret is required.", nameof(secret));

        var key = Encoding.UTF8.GetBytes(secret);
        if (key.Length < MinimumSecretSize)
            throw new ArgumentException("Signing secret must contain at least 32 UTF-8 bytes.", nameof(secret));

        var issuedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var expiresAt = payload.ExpiresAt.ToUnixTimeSeconds();
        if (expiresAt <= issuedAt)
            throw new ArgumentException("Token expiration must be in the future.", nameof(payload));

        var tokenClaims = new Dictionary<string, object?>
        {
            ["iss"] = payload.Issuer,
            ["aud"] = payload.Audience,
            ["sub"] = payload.Subject,
            ["iat"] = issuedAt,
            ["exp"] = expiresAt,
            ["jti"] = Guid.NewGuid().ToString("N")
        };

        if (payload.CommonClaims is not null)
        {
            if (payload.CommonClaims.Name is not null)
                tokenClaims.Add("name", payload.CommonClaims.Name);
            if (payload.CommonClaims.Email is not null)
                tokenClaims.Add("email", payload.CommonClaims.Email);
            if (payload.CommonClaims.Scopes is { Count: > 0 } scopes)
            {
                if (scopes.Any(scope => string.IsNullOrWhiteSpace(scope) || scope.Any(char.IsWhiteSpace)))
                    throw new ArgumentException("Scopes must be non-empty values without whitespace.", nameof(payload));

                tokenClaims.Add("scope", string.Join(' ', scopes));
            }
        }

        var header = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "HS256", typ = "JWT" }));
        var body = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(tokenClaims));
        var signingInput = $"{header}.{body}";
        var signature = HMACSHA256.HashData(key, Encoding.ASCII.GetBytes(signingInput));

        return $"{signingInput}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] value)
        => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}