namespace OCID.Domain.Dto
{
    /// <summary>Données de connexion envoyées par le front.</summary>
    /// <param name="Email">Email de l'utilisateur.</param>
    /// <param name="Password">Mot de passe en clair (jamais stocké ni loggé).</param>
    /// <param name="ClientId">Identifiant public de l'application visée.</param>
    public record LoginRequest(string Email, string Password, string ClientId);

    /// <summary>Réponse du login : l'étape MFA reste à faire.</summary>
    /// <param name="MfaToken">Token court à envoyer dans l'en-tête Authorization des appels 2mfa.</param>
    /// <param name="FirstConnexion">Vrai : le front doit afficher le QR code. Faux : il demande seulement le code.</param>
    public record LoginResult(string MfaToken, bool FirstConnexion);

    /// <summary>Code à 6 chiffres saisi par l'utilisateur.</summary>
    /// <param name="Code">Code affiché par l'application d'authentification.</param>
    public record CodeRequest(string Code);

    /// <summary>
    /// Utilisateur dont le code TOTP vient d'être validé.
    /// </summary>
    /// <param name="UserId">Identifiant de l'utilisateur qui se connecte</param>
    /// <param name="Email">Email de l'utilisateur qui se connecte</param>
    public record MfaUser(Guid UserId, string Email);
}
