using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Index(nameof(Jti), IsUnique = true)]
[Index(nameof(ExpiresAt))]
public class Token
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid UserId { get; set; }
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = default!;

    public Guid ApplicationId { get; set; }
    [ForeignKey(nameof(ApplicationId))]
    public Application Application { get; set; } = default!;

    [MaxLength(200)]
    public string Jti { get; set; } = default!;       // or a hash of the refresh token

    [MaxLength(20)]
    public string TokenType { get; set; } = default!; // "access" | "refresh"

    [MaxLength(1000)]
    public string Scope { get; set; } = default!;     // space-separated granted scopes

    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}