namespace OCID.Domain.Dto.User;

public sealed record UpdateUserRequest(
    string Email,
    bool IsDisabled,
    IReadOnlyList<string>? Scopes = null
);