namespace OCID.Domain.Dto.Auth;

public sealed record JwtTokenPayloadDto(
    string Issuer,
    string Audience,
    string Subject,
    DateTimeOffset ExpiresAt,
    JwtCommonClaimsDto? CommonClaims = null);