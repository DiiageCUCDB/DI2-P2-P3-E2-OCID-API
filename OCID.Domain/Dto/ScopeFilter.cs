using System.ComponentModel.DataAnnotations;

namespace OCID.Domain.Dto;

/// <summary>Filtres de recherche des scopes, cumulatifs ; un filtre absent est ignoré.</summary>
public class ScopeFilter
{
    /// <summary>Texte contenu dans le nom.</summary>
    [StringLength(100)]
    public string? Name { get; set; }

    /// <summary>Texte contenu dans la description.</summary>
    [StringLength(500)]
    public string? Description { get; set; }
}
