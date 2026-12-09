namespace OCID.Domain.Dto;

public sealed record MeDto(
    Guid Id,
    string Email,
    bool IsOverlord,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<MeApplicationDto> Applications);

public sealed record MeApplicationDto(
    Guid Id,
    string Name,
    string ClientId,
    IReadOnlyList<string> Scopes);

public sealed record MeSecurityDto(
    bool PasswordConfigured,
    IReadOnlyList<string> ExternalProviders);