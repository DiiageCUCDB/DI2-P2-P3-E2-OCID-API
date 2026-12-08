using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[PrimaryKey(nameof(UserId), nameof(ScopeId))]
public class UserScope
{
    public Guid UserId { get; set; }
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = default!;

    public Guid ScopeId { get; set; }
    [ForeignKey(nameof(ScopeId))]
    public Scope Scope { get; set; } = default!;

    public Guid? GrantedById { get; set; }
    [ForeignKey(nameof(GrantedById))]
    public User? GrantedBy { get; set; }

    public DateTimeOffset GrantedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeactivatedAt { get; set; }
}