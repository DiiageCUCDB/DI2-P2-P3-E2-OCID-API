using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OCID.Domain.Dto.Auth;
using OCID.Infrastructure.Security;

namespace OCID.Infrastructure.Tests.Security;

public class JwtTokenHelperTests
{
    private const string Secret = "a-test-signing-secret-that-is-at-least-32-bytes";

    [Fact]
    public void CreateToken_BuildsSignedHs256TokenWithRegisteredAndCommonClaims()
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);
        var payload = new JwtTokenPayloadDto(
            "ocid-api",
            "test-client",
            "user-123",
            expiresAt,
            new JwtCommonClaimsDto("Jane Doe", "jane@example.test", ["admin", "reader"], "read write"));

        var token = JwtTokenHelper.CreateToken(payload, Secret);
        var parts = token.Split('.');

        Assert.Equal(3, parts.Length);

        using var header = JsonDocument.Parse(DecodeBase64Url(parts[0]));
        Assert.Equal("HS256", header.RootElement.GetProperty("alg").GetString());
        Assert.Equal("JWT", header.RootElement.GetProperty("typ").GetString());

        using var claims = JsonDocument.Parse(DecodeBase64Url(parts[1]));
        Assert.Equal("ocid-api", claims.RootElement.GetProperty("iss").GetString());
        Assert.Equal("test-client", claims.RootElement.GetProperty("aud").GetString());
        Assert.Equal("user-123", claims.RootElement.GetProperty("sub").GetString());
        Assert.Equal("Jane Doe", claims.RootElement.GetProperty("name").GetString());
        Assert.Equal("jane@example.test", claims.RootElement.GetProperty("email").GetString());
        Assert.Equal("admin", claims.RootElement.GetProperty("role")[0].GetString());
        Assert.Equal("reader", claims.RootElement.GetProperty("role")[1].GetString());
        Assert.Equal("read write", claims.RootElement.GetProperty("scope").GetString());
        Assert.Equal(expiresAt.ToUnixTimeSeconds(), claims.RootElement.GetProperty("exp").GetInt64());
        Assert.True(claims.RootElement.GetProperty("iat").GetInt64() > 0);
        Assert.False(string.IsNullOrWhiteSpace(claims.RootElement.GetProperty("jti").GetString()));
        Assert.True(new HashSet<string>
        {
            "iss", "aud", "sub", "iat", "exp", "jti", "name", "email", "role", "scope"
        }.SetEquals(claims.RootElement.EnumerateObject().Select(claim => claim.Name)));

        var signingInput = $"{parts[0]}.{parts[1]}";
        var expectedSignature = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(Secret),
            Encoding.ASCII.GetBytes(signingInput));
        Assert.Equal(expectedSignature, DecodeBase64Url(parts[2]));
    }

    [Fact]
    public void CreateToken_RejectsSecretShorterThan256Bits()
    {
        var payload = CreatePayload(DateTimeOffset.UtcNow.AddMinutes(5));

        Assert.Throws<ArgumentException>(() => JwtTokenHelper.CreateToken(payload, "too-short"));
    }

    [Fact]
    public void CreateToken_RejectsExpiredToken()
    {
        var payload = CreatePayload(DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.Throws<ArgumentException>(() => JwtTokenHelper.CreateToken(payload, Secret));
    }


    private static JwtTokenPayloadDto CreatePayload(DateTimeOffset expiresAt)
        => new("ocid-api", "test-client", "user-123", expiresAt);

    private static byte[] DecodeBase64Url(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        base64 += new string('=', (4 - base64.Length % 4) % 4);
        return Convert.FromBase64String(base64);
    }
}