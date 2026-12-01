using System;
using System.Collections.Generic;
using System.Text;

namespace OCID.Domain.Dto
{
    public sealed record UserDto(
        Guid Id,
        string Email,
        bool IsOverlord,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt
    );

    public sealed record CreateUserRequest(
        string Email,
        string PasswordHash,
        bool IsOverlord = false
    );

    public sealed record UpdateUserRequest(
        string Email,
        bool IsOverlord
    );
}
