namespace OCID.Domain.Dto.Account;

public sealed record MeDto(
    Guid Id,
    string Email,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<MeApplicationDto> Applications);