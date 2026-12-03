using System.ComponentModel.DataAnnotations;

namespace OCID.Domain.Dto.Applications;

/// <summary>
/// Corps d'un remplacement complet d'application (<c>PUT</c>). Le <c>client_id</c> et le type de client
/// (confidentiel / public) ne sont pas modifiables ; le secret se régénère via <c>POST /{id}/secret</c>.
/// </summary>
public sealed record UpdateApplicationRequest
{
    /// <summary>Nom affiché (200 caractères maximum).</summary>
    [Required(AllowEmptyStrings = false)]
    [StringLength(200, MinimumLength = 1)]
    public string Name { get; init; } = default!;

    /// <summary>Application interne (pas d'écran de consentement).</summary>
    public bool IsFirstParty { get; init; }

    /// <summary>Nouvel ensemble d'URI de redirection (remplace l'existant). Absent ou vide : aucune.</summary>
    public IReadOnlyList<string>? RedirectUris { get; init; }

    /// <summary>Nouvel ensemble de scopes (remplace l'existant). Absent ou vide : aucun scope.</summary>
    public IReadOnlyList<string>? Scopes { get; init; }
}
