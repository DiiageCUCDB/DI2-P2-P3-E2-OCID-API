namespace OCID.Domain.Dto.Applications;

/// <summary>
/// Application cliente OAuth/OIDC telle qu'exposée par l'API. Le secret n'est jamais renvoyé ici.
/// </summary>
/// <param name="Id">Identifiant interne de l'application.</param>
/// <param name="Name">Nom affiché.</param>
/// <param name="ClientId">Identifiant public du client OAuth, généré par le serveur.</param>
/// <param name="IsConfidential">
/// <c>true</c> : client confidentiel (possède un secret) ; <c>false</c> : client public (PKCE uniquement).
/// </param>
/// <param name="IsFirstParty">Application interne (pas d'écran de consentement).</param>
/// <param name="RedirectUris">URI de redirection autorisées, triées.</param>
/// <param name="Scopes">Noms des scopes que l'application peut demander, triés.</param>
/// <param name="CreatedAt">Date de création.</param>
/// <param name="UpdatedAt">Date de dernière modification (y compris régénération du secret).</param>
public sealed record ApplicationDto(
    Guid Id,
    string Name,
    string ClientId,
    bool IsConfidential,
    bool IsFirstParty,
    IReadOnlyList<string> RedirectUris,
    IReadOnlyList<string> Scopes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
