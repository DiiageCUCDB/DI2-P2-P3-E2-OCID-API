using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Index(nameof(ClientId), IsUnique = true)]
public class Application
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [MaxLength(200)]
    public string Name { get; set; } = default!;

    [MaxLength(100)]
    public string ClientId { get; set; } = default!;

    [MaxLength(500)]
    public string? ClientSecretHash { get; set; }   // null = public client (PKCE only)

    public bool IsFirstParty { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ApplicationScope> AllowedScopes { get; set; } = [];
    public ICollection<ApplicationRedirectUri> RedirectUris { get; set; } = [];
}