namespace OCID.Domain.Dto.ExternalIdentity;

public sealed record ExternalConnectionDto(
    string Provider,
    string? Email,
    string? DisplayName,
    DateTimeOffset LinkedAt,
    DateTimeOffset? AccessTokenExpiresAt);