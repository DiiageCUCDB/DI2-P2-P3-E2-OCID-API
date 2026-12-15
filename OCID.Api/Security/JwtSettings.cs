using System.Text;

namespace OCID.Api.Security;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 480;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
            throw new InvalidOperationException("JWT issuer configuration is required.");
        if (string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("JWT audience configuration is required.");
        if (Encoding.UTF8.GetByteCount(Key) < 32)
            throw new InvalidOperationException("JWT key must contain at least 32 UTF-8 bytes.");
        if (ExpirationMinutes <= 0)
            throw new InvalidOperationException("JWT expiration must be greater than zero minutes.");
    }
}