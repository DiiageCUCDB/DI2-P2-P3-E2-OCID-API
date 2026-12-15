namespace OCID.Domain.Dto.Auth;

/// <summary>Code à 6 chiffres saisi par l'utilisateur.</summary>
/// <param name="Code">Code affiché par l'application d'authentification.</param>
public record CodeRequest(string Code);