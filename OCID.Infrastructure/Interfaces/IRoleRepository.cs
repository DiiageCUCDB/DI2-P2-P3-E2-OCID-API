using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces;

public interface IRoleRepository
{
    /// <summary>
    /// Retourne une page de rôles (scopes inclus), triés par nom, et le nombre total de rôles correspondant au filtre.
    /// </summary>
    /// <param name="search">Texte recherché dans le nom ou la description ; <c>null</c> pour ne pas filtrer.</param>
    Task<(IReadOnlyList<Role> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Retourne un rôle avec ses scopes, ou <c>null</c> s'il n'existe pas.</summary>
    Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Indique si un rôle porte déjà ce nom (hors <paramref name="excludeId"/>).</summary>
    Task<bool> NameExistsAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>Retourne les scopes dont le nom figure dans <paramref name="names"/> (les noms inconnus sont ignorés).</summary>
    Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
        IReadOnlyCollection<string> names, CancellationToken cancellationToken = default);

    /// <summary>Indique si au moins un utilisateur porte ce rôle.</summary>
    Task<bool> HasUsersAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Crée un rôle et ses liens vers les scopes ; retourne le rôle relu avec ses scopes.</summary>
    Task<Role> AddAsync(Role role, IReadOnlyCollection<Guid> scopeIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remplace le nom, la description et l'ensemble des scopes d'un rôle.
    /// Retourne le rôle mis à jour avec ses scopes, ou <c>null</c> s'il n'existe pas.
    /// </summary>
    Task<Role?> UpdateAsync(
        Guid id, string name, string? description, IReadOnlyCollection<Guid> scopeIds,
        CancellationToken cancellationToken = default);

    /// <summary>Supprime un rôle ; retourne <c>false</c> s'il n'existe pas.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
