using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Index(nameof(Provider), nameof(Subject), IsUnique = true)]
[Index(nameof(UserId), nameof(Provider), IsUnique = true)]
public class ExternalIdentity
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid UserId { get; set; }

    [MaxLength(40)]
    public string Provider { get; set; } = default!;

    [MaxLength(300)]
    public string Subject { get; set; } = default!;

    [MaxLength(320)]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? DisplayName { get; set; }

    public string? ProtectedAccessToken { get; set; }
    public string? ProtectedRefreshToken { get; set; }
    public DateTimeOffset? AccessTokenExpiresAt { get; set; }
    public string? GrantedScopes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = default!;
}