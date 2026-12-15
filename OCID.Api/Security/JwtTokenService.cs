using Microsoft.Extensions.Options;
using OCID.Domain.Dto.Auth;
using OCID.Infrastructure.Security;

namespace OCID.Api.Security;

public sealed class JwtTokenService(IOptions<JwtSettings> settings)
{
    public string CreateToken(string subject, JwtCommonClaimsDto? commonClaims = null)
    {
        var jwtSettings = settings.Value;
        jwtSettings.Validate();

        var payload = new JwtTokenPayloadDto(
            jwtSettings.Issuer,
            jwtSettings.Audience,
            subject,
            DateTimeOffset.UtcNow.AddMinutes(jwtSettings.ExpirationMinutes),
            commonClaims);

        return JwtTokenHelper.CreateToken(payload, jwtSettings.Key);
    }
}