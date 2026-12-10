using System.ComponentModel.DataAnnotations;

namespace OCID.Domain.Dto.Role;

/// <summary>
/// Corps d'une création (<c>POST</c>) ou d'un remplacement complet (<c>PUT</c>) de rôle.
/// </summary>
public sealed record SaveRoleRequest
{
    /// <summary>Nom unique du rôle (100 caractères maximum).</summary>
    [Required(AllowEmptyStrings = false)]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; init; } = default!;

    /// <summary>Description facultative (500 caractères maximum).</summary>
    [StringLength(500)]
    public string? Description { get; init; }

    /// <summary>Noms des scopes à accorder au rôle. Absent ou vide : aucun scope.</summary>
    public IReadOnlyList<string>? Scopes { get; init; }
}
