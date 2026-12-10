using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OCID.Api.Security;

public static class JwtTokenValidator
{
    private const int MaximumTokenLength = 16_384;
    private const long ClockSkewSeconds = 30;

    public static bool TryValidate(string token, JwtSettings settings, out ClaimsPrincipal principal)
    {
        principal = new ClaimsPrincipal();

        if (string.IsNullOrWhiteSpace(token) || token.Length > MaximumTokenLength)
            return false;

        var parts = token.Split('.');
        if (parts.Length != 3)
            return false;

        try
        {
            settings.Validate();

            var headerBytes = DecodeBase64Url(parts[0]);
            var payloadBytes = DecodeBase64Url(parts[1]);
            var signature = DecodeBase64Url(parts[2]);

            using var header = JsonDocument.Parse(headerBytes);
            if (!HasUniqueProperties(header.RootElement)
                || !header.RootElement.TryGetProperty("alg", out var algorithm)
                || algorithm.ValueKind != JsonValueKind.String
                || algorithm.GetString() != "HS256"
                || !header.RootElement.TryGetProperty("typ", out var type)
                || type.ValueKind != JsonValueKind.String
                || !string.Equals(type.GetString(), "JWT", StringComparison.OrdinalIgnoreCase)
                || header.RootElement.EnumerateObject().Any(property => property.Name is not ("alg" or "typ")))
                return false;

            if (signature.Length != 32)
                return false;

            var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
            var expectedSignature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(settings.Key), signingInput);
            if (!CryptographicOperations.FixedTimeEquals(signature, expectedSignature))
                return false;

            using var payload = JsonDocument.Parse(payloadBytes);
            var claims = payload.RootElement;
            if (claims.ValueKind != JsonValueKind.Object || !HasUniqueProperties(claims))
                return false;

            var allowedClaims = new HashSet<string>(StringComparer.Ordinal)
            {
                "iss", "aud", "sub", "iat", "exp", "nbf", "jti", "name", "email", "scope"
            };
            if (claims.EnumerateObject().Any(property => !allowedClaims.Contains(property.Name)))
                return false;

            if (!TryGetString(claims, "iss", out var issuer)
                || issuer != settings.Issuer
                || !HasAudience(claims, settings.Audience)
                || !TryGetString(claims, "sub", out var subject)
                || string.IsNullOrWhiteSpace(subject)
                || !TryGetString(claims, "jti", out var tokenId)
                || string.IsNullOrWhiteSpace(tokenId)
                || !TryGetInt64(claims, "exp", out var expiresAt)
                || !TryGetInt64(claims, "iat", out var issuedAt))
                return false;

            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (expiresAt <= now - ClockSkewSeconds || issuedAt > now + ClockSkewSeconds)
                return false;

            if (claims.TryGetProperty("nbf", out var notBefore)
                && (!notBefore.TryGetInt64(out var notBeforeTime) || notBeforeTime > now + ClockSkewSeconds))
                return false;

            var identity = new ClaimsIdentity(
                JwtAuthenticationDefaults.Scheme,
                ClaimTypes.Name,
                ClaimTypes.Role);
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject));
            identity.AddClaim(new Claim("iss", issuer));
            identity.AddClaim(new Claim("aud", settings.Audience));
            identity.AddClaim(new Claim("jti", tokenId));

            if (claims.TryGetProperty("name", out var name))
            {
                if (name.ValueKind != JsonValueKind.String)
                    return false;
                identity.AddClaim(new Claim(ClaimTypes.Name, name.GetString()!));
            }

            if (claims.TryGetProperty("email", out var email))
            {
                if (email.ValueKind != JsonValueKind.String)
                    return false;
                identity.AddClaim(new Claim(ClaimTypes.Email, email.GetString()!));
            }

            if (claims.TryGetProperty("scope", out var scope))
            {
                if (scope.ValueKind != JsonValueKind.String)
                    return false;

                foreach (var value in scope.GetString()!.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                    identity.AddClaim(new Claim("scope", value));
            }

            principal = new ClaimsPrincipal(identity);
            return true;
        }
        catch (Exception exception) when (exception is JsonException or FormatException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    private static bool HasAudience(JsonElement claims, string expectedAudience)
    {
        if (!claims.TryGetProperty("aud", out var audience))
            return false;

        if (audience.ValueKind == JsonValueKind.String)
            return audience.GetString() == expectedAudience;

        return audience.ValueKind == JsonValueKind.Array
            && audience.EnumerateArray().Any(value => value.ValueKind == JsonValueKind.String && value.GetString() == expectedAudience);
    }

    private static bool TryGetString(JsonElement element, string propertyName, out string value)
    {
        value = string.Empty;
        if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String)
            return false;

        value = property.GetString()!;
        return true;
    }

    private static bool TryGetInt64(JsonElement element, string propertyName, out long value)
    {
        value = 0;
        return element.TryGetProperty(propertyName, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt64(out value);
    }

    private static bool HasUniqueProperties(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return false;

        var names = new HashSet<string>(StringComparer.Ordinal);
        return element.EnumerateObject().All(property => names.Add(property.Name));
    }

    private static byte[] DecodeBase64Url(string value)
    {
        if (value.Length == 0 || value.Any(character =>
                !(character is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_')))
            throw new FormatException("Invalid Base64URL value.");

        var base64 = value.Replace('-', '+').Replace('_', '/');
        base64 += new string('=', (4 - base64.Length % 4) % 4);
        return Convert.FromBase64String(base64);
    }
}