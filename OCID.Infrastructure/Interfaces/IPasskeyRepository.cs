using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces;

/// <summary>Accès aux passkeys enregistrées par les utilisateurs.</summary>
public interface IPasskeyRepository
{
    /// <summary>Passkeys d'un utilisateur, de la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<UserPasskey>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Passkey correspondant à un identifiant de clé, avec son utilisateur, ou null.</summary>
    Task<UserPasskey?> GetByCredentialIdAsync(byte[] credentialId, CancellationToken cancellationToken = default);

    /// <summary>Indique si un identifiant de clé est déjà enregistré, quel que soit l'utilisateur.</summary>
    Task<bool> CredentialIdExistsAsync(byte[] credentialId, CancellationToken cancellationToken = default);

    /// <summary>Enregistre une passkey ; renvoie false si son identifiant de clé existe déjà.</summary>
    Task<bool> AddAsync(UserPasskey passkey, CancellationToken cancellationToken = default);

    /// <summary>Met à jour le compteur et la date d'utilisation après une connexion réussie.</summary>
    Task RecordUseAsync(
        Guid passkeyId,
        long signCount,
        bool isBackedUp,
        DateTimeOffset usedAt,
        CancellationToken cancellationToken = default);

    /// <summary>Supprime une passkey de l'utilisateur ; renvoie false si elle n'existe pas ou appartient à un autre.</summary>
    Task<bool> DeleteAsync(Guid userId, Guid passkeyId, CancellationToken cancellationToken = default);
}
