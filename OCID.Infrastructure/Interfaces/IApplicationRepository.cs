using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces;

public interface IApplicationRepository
{
    /// <summary>
    /// Retourne une page d'applications (scopes et URI inclus), triées par nom, et le nombre total correspondant au filtre.
    /// </summary>
    /// <param name="search">Texte recherché dans le nom ou le <c>ClientId</c> ; <c>null</c> pour ne pas filtrer.</param>
    Task<(IReadOnlyList<Application> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Retourne une application avec ses scopes et URI de redirection, ou <c>null</c>.</summary>
    Task<Application?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Retourne les scopes dont le nom figure dans <paramref name="names"/> (les noms inconnus sont ignorés).</summary>
    Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
        IReadOnlyCollection<string> names, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crée une application, ses liens vers les scopes et ses URI de redirection ; retourne l'application relue.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">Le <c>ClientId</c> existe déjà.</exception>
    Task<Application> AddAsync(
        Application application, IReadOnlyCollection<Guid> scopeIds, IReadOnlyCollection<string> redirectUris,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Remplace le nom, le caractère first-party, les scopes et les URI de redirection.
    /// Retourne l'application mise à jour, ou <c>null</c> si elle n'existe pas.
    /// </summary>
    Task<Application?> UpdateAsync(
        Guid id, string name, bool isFirstParty, IReadOnlyCollection<Guid> scopeIds,
        IReadOnlyCollection<string> redirectUris, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remplace le hash du secret client. Retourne l'application mise à jour, ou <c>null</c> si elle n'existe pas.
    /// </summary>
    Task<Application?> UpdateSecretHashAsync(
        Guid id, string secretHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime une application (scopes, URI et jetons en cascade) ; retourne <c>false</c> si elle n'existe pas.
    /// </summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
