using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Index(nameof(Email), IsUnique = true)]
public class User
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [MaxLength(320)]
    public string Email { get; set; } = default!;

    [MaxLength(500)]
    public string PasswordHash { get; set; } = default!;

    public bool IsOverlord { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<UserRole> UserRoles { get; set; } = [];

    // Needed because UserScope has two navigations to User (User and GrantedBy)
    [InverseProperty(nameof(UserScope.User))]
    public ICollection<UserScope> UserScopes { get; set; } = [];
}