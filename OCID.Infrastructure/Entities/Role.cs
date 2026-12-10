using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Index(nameof(Name), IsUnique = true)]
public class Role
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [MaxLength(100)]
    public string Name { get; set; } = default!;

    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>Jeton de concurrence optimiste (rowversion SQL Server), géré par la base.</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = default!;

    public ICollection<RoleScope> RoleScopes { get; set; } = [];
    public ICollection<UserRole> UserRoles { get; set; } = [];
}