namespace OCID.Domain.Dto.Account;

public sealed record MeSecurityDto(
    bool PasswordConfigured,
    IReadOnlyList<string> ExternalProviders);