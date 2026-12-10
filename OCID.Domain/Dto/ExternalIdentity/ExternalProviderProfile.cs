namespace OCID.Domain.Dto.ExternalIdentity;

public sealed record ExternalProviderProfile(
    string Provider,
    string Subject,
    string? Email,
    string? DisplayName,
    string? AccessToken,
    string? RefreshToken,
    DateTimeOffset? AccessTokenExpiresAt,
    string? GrantedScopes);