namespace OCID.Domain.Dto.Account;

public sealed record MeDto(
    Guid Id,
    string Email,
    bool IsOverlord,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<MeApplicationDto> Applications);