using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[PrimaryKey(nameof(RoleId), nameof(ScopeId))]
public class RoleScope
{
    public Guid RoleId { get; set; }
    [ForeignKey(nameof(RoleId))]
    public Role Role { get; set; } = default!;

    public Guid ScopeId { get; set; }
    [ForeignKey(nameof(ScopeId))]
    public Scope Scope { get; set; } = default!;
}
