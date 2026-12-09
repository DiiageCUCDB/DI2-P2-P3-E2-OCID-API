namespace OCID.Domain.Dto.User;

public sealed record UserDto(
    Guid Id,
    string Email,
    bool IsDisabled,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<string> Scopes
);