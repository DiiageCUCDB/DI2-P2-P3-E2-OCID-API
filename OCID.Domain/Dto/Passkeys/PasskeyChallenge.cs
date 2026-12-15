namespace OCID.Domain.Dto.Passkeys;

/// <summary>
/// Cérémonie WebAuthn en cours, gardée quelques minutes entre l'appel « options » et l'appel « verify ».
/// </summary>
/// <param name="OptionsJson">Options envoyées au navigateur, dont le challenge à signer.</param>
/// <param name="UserId">Utilisateur qui enregistre une passkey ; null pour une connexion.</param>
public sealed record PasskeyChallenge(string OptionsJson, Guid? UserId);
