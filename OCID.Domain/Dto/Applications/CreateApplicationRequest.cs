using System.ComponentModel.DataAnnotations;

namespace OCID.Domain.Dto.Applications;

/// <summary>
/// Corps d'une création d'application (<c>POST</c>). Le <c>client_id</c> et, pour un client confidentiel,
/// le secret sont générés par le serveur.
/// </summary>
public sealed record CreateApplicationRequest
{
    /// <summary>Nom affiché (200 caractères maximum).</summary>
    [Required(AllowEmptyStrings = false)]
    [StringLength(200, MinimumLength = 1)]
    public string Name { get; init; } = default!;

    /// <summary>
    /// <c>true</c> : client confidentiel, un secret est généré et renvoyé une seule fois.
    /// <c>false</c> (défaut) : client public, PKCE uniquement. Ne peut plus être changé ensuite.
    /// </summary>
    public bool IsConfidential { get; init; }

    /// <summary>Application interne (pas d'écran de consentement).</summary>
    public bool IsFirstParty { get; init; }

    /// <summary>
    /// URI de redirection autorisées : absolues, en <c>https</c> (ou <c>http</c> sur loopback), sans fragment.
    /// Absent ou vide : aucune.
    /// </summary>
    public IReadOnlyList<string>? RedirectUris { get; init; }

    /// <summary>Noms des scopes que l'application peut demander. Absent ou vide : aucun scope.</summary>
    public IReadOnlyList<string>? Scopes { get; init; }
}
