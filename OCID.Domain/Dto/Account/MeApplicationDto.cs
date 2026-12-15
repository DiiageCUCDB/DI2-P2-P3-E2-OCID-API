namespace OCID.Domain.Dto.Account;

public sealed record MeApplicationDto(
    Guid Id,
    string Name,
    string ClientId,
    IReadOnlyList<string> Scopes);