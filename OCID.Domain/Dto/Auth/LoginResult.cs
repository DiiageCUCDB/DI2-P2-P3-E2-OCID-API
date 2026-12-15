namespace OCID.Domain.Dto.Auth;

/// <summary>Réponse du login : l'étape MFA reste à faire.</summary>
/// <param name="MfaToken">Token court à envoyer dans l'en-tête Authorization des appels 2mfa.</param>
/// <param name="FirstConnexion">Vrai : le front doit afficher le QR code. Faux : il demande seulement le code.</param>
public record LoginResult(string MfaToken, bool FirstConnexion);