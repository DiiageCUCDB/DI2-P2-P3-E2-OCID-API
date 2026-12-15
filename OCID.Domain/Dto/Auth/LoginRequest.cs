namespace OCID.Domain.Dto.Auth;

/// <summary>Données de connexion envoyées par le front.</summary>
/// <param name="Email">Email de l'utilisateur.</param>
/// <param name="Password">Mot de passe en clair (jamais stocké ni loggé).</param>
/// <param name="ClientId">Identifiant public de l'application visée.</param>
public record LoginRequest(string Email, string Password, string ClientId);

