using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces;

/// <summary>
/// Accès aux données de l'authentification et du 2e facteur. Aucune logique métier.
/// </summary>
public interface IAuthRepository
{
    /// <summary>
    /// Cherche un utilisateur par email.
    /// </summary>
    /// <param name="email">Email pour trouver l'utilisateur</param>
    /// <returns>L'utilisateur si il existe</returns>
    Task<User?> FindUserByEmailAsync(string email);

    /// <summary>
    /// Cherche une application par son ClientId public.
    /// </summary>
    /// <param name="clientId">Id de l'application cherchée</param>
    /// <returns>L'application si elle existe</returns>
    Task<Application?> FindApplicationByClientIdAsync(string clientId);

    /// <summary>
    /// Cherche la configuration MFA d'un utilisateur pour une application.
    /// </summary>
    /// <param name="userId">Id de l'utilisateur lié</param>
    /// <param name="appId">Id de l'application liée</param>
    /// <returns>La configuration si elle existe</returns>
    Task<UserApplicationMfa?> GetMfaAsync(Guid userId, Guid appId);

    /// <summary>
    /// Ajoute une configuration MFA et l'enregistre.
    /// </summary>
    /// <param name="mfa">La mfa à ajouter</param>
    Task AddMfaAsync(UserApplicationMfa mfa);

    /// <summary>
    /// Renvoie l'email d'un utilisateur (affiché dans l'authenticator).
    /// </summary>
    /// <param name="userId">Id de l'utilisateur cherche</param>
    /// <returns>L'email si il existe</returns>
    Task<string> GetUserEmailAsync(Guid userId);

    /// <summary>
    /// Renvoie le nom d'une application (affiché dans l'authenticator).
    /// </summary>
    /// <param name="appId">Id de l'application cherchée</param>
    /// <returns>Le nom de l'application si il existe</returns>
    Task<string> GetApplicationNameAsync(Guid appId);

    /// <summary>
    /// Enregistre les modifications en cours.
    /// </summary>
    Task SaveChangesAsync();
}