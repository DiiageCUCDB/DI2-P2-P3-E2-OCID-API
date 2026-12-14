namespace OCID.Domain.Dto.Auth;

/// <summary>Utilisateur dont le code TOTP vient d'être validé.</summary>
/// <param name="UserId">Identifiant de l'utilisateur qui se connecte</param>
/// <param name="Email">Email de l'utilisateur qui se connecte</param>
public record MfaUser(Guid UserId, string Email);
