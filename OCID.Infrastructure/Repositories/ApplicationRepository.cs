using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Exceptions;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class ApplicationRepository : IApplicationRepository
{
    private const int MaxUpdateAttempts = 3;

    private readonly AppDbContext _db;
    private readonly Func<DbUpdateException, bool> _isDuplicateScopeLink;

    /// <param name="db">Contexte EF Core.</param>
    /// <param name="isDuplicateScopeLink">
    /// Reconnaît, dans l'erreur du fournisseur, une clé en double sur la table <c>ApplicationScopes</c>.
    /// Par défaut : SQL Server (erreurs 2627 / 2601). Les tests SQLite fournissent leur propre détection.
    /// </param>
    public ApplicationRepository(AppDbContext db, Func<DbUpdateException, bool>? isDuplicateScopeLink = null)
    {
        _db = db;
        _isDuplicateScopeLink = isDuplicateScopeLink ?? IsSqlServerDuplicateScopeLink;
    }

    public static bool IsSqlServerDuplicateScopeLink(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2627 or 2601 } sql
        && sql.Message.Contains(nameof(AppDbContext.ApplicationScopes), StringComparison.Ordinal);

    public async Task<(IReadOnlyList<Application> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken ct = default)
    {
        var query = _db.Applications.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => a.Name.Contains(search) || a.ClientId.Contains(search));

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(a => a.AllowedScopes).ThenInclude(s => s.Scope)
            .Include(a => a.RedirectUris)
            .AsSplitQuery()
            .OrderBy(a => a.Name).ThenBy(a => a.ClientId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Application?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await LoadWithDetails(id).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
        IReadOnlyCollection<string> names, CancellationToken ct = default)
    {
        var wanted = names.ToList();
        return await _db.Scopes.AsNoTracking().Where(s => wanted.Contains(s.Name)).ToListAsync(ct);
    }

    public async Task<Application> AddAsync(
        Application application, IReadOnlyCollection<Guid> scopeIds, IReadOnlyCollection<string> redirectUris,
        CancellationToken ct = default)
    {
        application.AllowedScopes = scopeIds
            .Select(scopeId => new ApplicationScope { ApplicationId = application.Id, ScopeId = scopeId })
            .ToList();
        application.RedirectUris = redirectUris
            .Select(uri => new ApplicationRedirectUri { ApplicationId = application.Id, Uri = uri })
            .ToList();

        _db.Applications.Add(application);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
        {
            _db.ChangeTracker.Clear();

            // L'index unique IX_Applications_ClientId a refusé l'insertion.
            if (await _db.Applications.AnyAsync(a => a.ClientId == application.ClientId, ct))
                throw new ConflictException(
                    $"An application with client id '{application.ClientId}' already exists.", exception);

            throw;
        }

        _db.ChangeTracker.Clear();
        return await LoadWithDetails(application.Id).FirstAsync(ct);
    }

    /// <summary>
    /// Remplace nom, first-party, scopes et URI. Même stratégie que <see cref="RoleRepository.UpdateAsync"/> :
    /// la colonne <c>RowVersion</c> fait échouer l'écriture si l'application a changé depuis sa lecture, on relit
    /// et on réapplique (PUT = remplacement complet, la dernière écriture gagne).
    /// </summary>
    public async Task<Application?> UpdateAsync(
        Guid id, string name, bool isFirstParty, IReadOnlyCollection<Guid> scopeIds,
        IReadOnlyCollection<string> redirectUris, CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            var application = await _db.Applications
                .Include(a => a.AllowedScopes)
                .Include(a => a.RedirectUris)
                .AsSplitQuery()
                .FirstOrDefaultAsync(a => a.Id == id, ct);
            if (application is null) return null;

            application.Name = name;
            application.IsFirstParty = isFirstParty;
            // Change toujours : garantit un UPDATE de la ligne, donc le contrôle et l'incrément de RowVersion.
            application.UpdatedAt = DateTimeOffset.UtcNow;

            foreach (var link in application.AllowedScopes.Where(s => !scopeIds.Contains(s.ScopeId)).ToList())
                application.AllowedScopes.Remove(link);

            var existingScopes = application.AllowedScopes.Select(s => s.ScopeId).ToHashSet();
            var addedScopeIds = scopeIds.Where(s => !existingScopes.Contains(s)).ToList();
            foreach (var scopeId in addedScopeIds)
                application.AllowedScopes.Add(new ApplicationScope { ApplicationId = id, ScopeId = scopeId });

            foreach (var uri in application.RedirectUris.Where(u => !redirectUris.Contains(u.Uri)).ToList())
                _db.ApplicationRedirectUris.Remove(uri);

            var existingUris = application.RedirectUris.Select(u => u.Uri).ToHashSet(StringComparer.Ordinal);
            foreach (var uri in redirectUris.Where(u => !existingUris.Contains(u)))
                _db.ApplicationRedirectUris.Add(new ApplicationRedirectUri { ApplicationId = id, Uri = uri });

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                // RowVersion modifiée (ou ligne supprimée) depuis la lecture : on relit et on réapplique.
                _db.ChangeTracker.Clear();
                if (attempt >= MaxUpdateAttempts) throw ConcurrentUpdateConflict(id, exception);
                continue;
            }
            catch (DbUpdateException exception)
            {
                _db.ChangeTracker.Clear();

                // Seul cas transitoire : une autre requête a inséré entre-temps un des liens application-scope
                // qu'on ajoutait. On ne réessaie que si l'erreur du fournisseur est bien une clé en double sur
                // ApplicationScopes, que ce lien existe désormais et que tous les scopes ajoutés existent encore.
                // Toute autre erreur (clé étrangère, autre contrainte...) n'est pas un conflit de concurrence.
                if (!_isDuplicateScopeLink(exception) || !await IsDuplicateScopeLinkRaceAsync(id, addedScopeIds, ct))
                    throw;
                if (attempt >= MaxUpdateAttempts) throw ConcurrentUpdateConflict(id, exception);
                continue;
            }

            _db.ChangeTracker.Clear();
            // Null si l'application a été supprimée juste après l'écriture : le service renvoie alors 404.
            return await LoadWithDetails(id).FirstOrDefaultAsync(ct);
        }
    }

    private async Task<bool> IsDuplicateScopeLinkRaceAsync(Guid id, List<Guid> addedScopeIds, CancellationToken ct)
    {
        if (addedScopeIds.Count == 0) return false;

        var linkInsertedElsewhere = await _db.ApplicationScopes
            .AnyAsync(s => s.ApplicationId == id && addedScopeIds.Contains(s.ScopeId), ct);
        if (!linkInsertedElsewhere) return false;

        var existingScopes = await _db.Scopes.CountAsync(s => addedScopeIds.Contains(s.Id), ct);
        return existingScopes == addedScopeIds.Count;
    }

    private static ConflictException ConcurrentUpdateConflict(Guid id, Exception inner) =>
        new($"Application '{id}' was modified concurrently, please retry.", inner);

    public async Task<Application?> UpdateSecretHashAsync(Guid id, string secretHash, CancellationToken ct = default)
    {
        // UPDATE direct : la RowVersion est incrémentée par SQL Server.
        var updated = await _db.Applications
            .Where(a => a.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.ClientSecretHash, secretHash)
                .SetProperty(a => a.UpdatedAt, DateTimeOffset.UtcNow), ct);

        return updated == 0 ? null : await LoadWithDetails(id).FirstOrDefaultAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        // ApplicationScopes, ApplicationRedirectUris et Tokens sont supprimés en cascade par la base.
        var deleted = await _db.Applications.Where(a => a.Id == id).ExecuteDeleteAsync(ct);
        return deleted > 0;
    }

    /// <summary>Application + scopes + URI, lue sans suivi (même raison que pour les rôles).</summary>
    private IQueryable<Application> LoadWithDetails(Guid id) =>
        _db.Applications
            .AsNoTracking()
            .Include(a => a.AllowedScopes).ThenInclude(s => s.Scope)
            .Include(a => a.RedirectUris)
            .AsSplitQuery()
            .Where(a => a.Id == id);
}
