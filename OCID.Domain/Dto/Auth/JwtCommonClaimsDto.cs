namespace OCID.Domain.Dto.Auth;

public sealed record JwtCommonClaimsDto(
    string? Name = null,
    string? Email = null,
    IReadOnlyList<string>? Scopes = null);