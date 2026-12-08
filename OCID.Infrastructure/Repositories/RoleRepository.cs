using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Exceptions;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class RoleRepository : IRoleRepository
{
    private const int MaxUpdateAttempts = 3;

    private readonly AppDbContext _db;

    public RoleRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Role> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken ct = default)
    {
        var query = _db.Roles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(r =>
                r.Name.Contains(search) || (r.Description != null && r.Description.Contains(search)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(r => r.RoleScopes).ThenInclude(rs => rs.Scope)
            .OrderBy(r => r.Name)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Role?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await LoadWithScopes(id).FirstOrDefaultAsync(ct);

    public async Task<bool> NameExistsAsync(string name, Guid? excludeId = null, CancellationToken ct = default)
        => await _db.Roles.AnyAsync(r => r.Name == name && (excludeId == null || r.Id != excludeId), ct);

    public async Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
        IReadOnlyCollection<string> names, CancellationToken ct = default)
    {
        var wanted = names.ToList();
        return await _db.Scopes.AsNoTracking().Where(s => wanted.Contains(s.Name)).ToListAsync(ct);
    }

    public async Task<bool> HasUsersAsync(Guid id, CancellationToken ct = default)
        => await _db.UserRoles.AnyAsync(ur => ur.RoleId == id, ct);

    public async Task<Role> AddAsync(Role role, IReadOnlyCollection<Guid> scopeIds, CancellationToken ct = default)
    {
        role.RoleScopes = scopeIds.Select(scopeId => new RoleScope { RoleId = role.Id, ScopeId = scopeId }).ToList();
        _db.Roles.Add(role);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
        {
            _db.ChangeTracker.Clear();

            // L'index unique IX_Roles_Name a refusé l'insertion : le nom a été pris entre la vérification
            // du service et l'écriture.
            if (await NameExistsAsync(role.Name, null, ct))
                throw new ConflictException($"A role named '{role.Name}' already exists.", exception);

            throw;
        }

        return await LoadWithScopes(role.Id).FirstAsync(ct);
    }

    /// <summary>
    /// Remplace nom, description et scopes. Pas de verrou SQL : la colonne <c>RowVersion</c> ([Timestamp]) fait
    /// échouer l'écriture si le rôle a changé depuis sa lecture, et on relit puis on réapplique (PUT = remplacement
    /// complet, la dernière écriture gagne). Le nom reste protégé par l'index unique <c>IX_Roles_Name</c>.
    /// </summary>
    public async Task<Role?> UpdateAsync(
        Guid id, string name, string? description, IReadOnlyCollection<Guid> scopeIds, CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            var role = await _db.Roles
                .Include(r => r.RoleScopes)
                .FirstOrDefaultAsync(r => r.Id == id, ct);
            if (role is null) return null;

            role.Name = name;
            role.Description = description;

            // Force un UPDATE de la ligne Roles même si seuls les scopes changent : c'est lui qui porte le
            // contrôle de RowVersion (WHERE RowVersion = valeur lue) et qui incrémente la version.
            _db.Entry(role).Property(r => r.Name).IsModified = true;

            // Remplacement de l'ensemble : on retire les liens en trop et on ajoute les manquants.
            var toRemove = role.RoleScopes.Where(rs => !scopeIds.Contains(rs.ScopeId)).ToList();
            foreach (var link in toRemove) role.RoleScopes.Remove(link);

            var existing = role.RoleScopes.Select(rs => rs.ScopeId).ToHashSet();
            foreach (var scopeId in scopeIds.Where(s => !existing.Contains(s)))
                role.RoleScopes.Add(new RoleScope { RoleId = role.Id, ScopeId = scopeId });

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception)
            {
                _db.ChangeTracker.Clear();

                // Nom pris par un autre rôle entre la vérification du service et l'écriture (IX_Roles_Name).
                if (await NameExistsAsync(name, id, ct))
                    throw new ConflictException($"A role named '{name}' already exists.", exception);

                // Sinon : modification concurrente (RowVersion) ou lien de scope déjà inséré par une autre
                // requête. On repart d'un état propre ; après MaxUpdateAttempts échecs on laisse remonter.
                if (attempt >= MaxUpdateAttempts) throw;
                continue;
            }

            _db.ChangeTracker.Clear();
            return await LoadWithScopes(id).FirstAsync(ct);
        }
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        // Les liens RoleScope sont supprimés en cascade par la base.
        var deleted = await _db.Roles.Where(r => r.Id == id).ExecuteDeleteAsync(ct);
        return deleted > 0;
    }

    /// <summary>
    /// Rôle + scopes, lu sans suivi : le contexte étant partagé par toute la requête, on évite de renvoyer
    /// des entités suivies dont l'état pourrait différer de la base.
    /// </summary>
    private IQueryable<Role> LoadWithScopes(Guid id) =>
        _db.Roles
            .AsNoTracking()
            .Include(r => r.RoleScopes).ThenInclude(rs => rs.Scope)
            .Where(r => r.Id == id);
}