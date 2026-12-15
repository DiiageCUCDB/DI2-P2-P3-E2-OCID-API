namespace OCID.Domain.Dto.Passkeys;

/// <summary>Utilisateur reconnu grâce à sa passkey, pour qui ouvrir la session.</summary>
public sealed record PasskeySignInResult(Guid UserId, string Email);
