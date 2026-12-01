using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public RoleRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<(IReadOnlyList<Role> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var query = db.Roles.AsNoTracking();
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
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await LoadWithScopes(db, id).AsNoTracking().FirstOrDefaultAsync(ct);
    }

    public async Task<bool> NameExistsAsync(string name, Guid? excludeId = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Roles.AnyAsync(r => r.Name == name && (excludeId == null || r.Id != excludeId), ct);
    }

    public async Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
        IReadOnlyCollection<string> names, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var wanted = names.ToList();
        return await db.Scopes.AsNoTracking().Where(s => wanted.Contains(s.Name)).ToListAsync(ct);
    }

    public async Task<bool> HasUsersAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.UserRoles.AnyAsync(ur => ur.RoleId == id, ct);
    }

    public async Task<Role> AddAsync(Role role, IReadOnlyCollection<Guid> scopeIds, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        role.RoleScopes = scopeIds.Select(scopeId => new RoleScope { RoleId = role.Id, ScopeId = scopeId }).ToList();
        db.Roles.Add(role);
        await db.SaveChangesAsync(ct);

        return await LoadWithScopes(db, role.Id).AsNoTracking().FirstAsync(ct);
    }

    public async Task<Role?> UpdateAsync(
        Guid id, string name, string? description, IReadOnlyCollection<Guid> scopeIds, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var role = await db.Roles.Include(r => r.RoleScopes).FirstOrDefaultAsync(r => r.Id == id, ct);
        if (role is null) return null;

        role.Name = name;
        role.Description = description;

        // Remplacement de l'ensemble : on retire les liens en trop et on ajoute les manquants.
        var toRemove = role.RoleScopes.Where(rs => !scopeIds.Contains(rs.ScopeId)).ToList();
        foreach (var link in toRemove) role.RoleScopes.Remove(link);

        var existing = role.RoleScopes.Select(rs => rs.ScopeId).ToHashSet();
        foreach (var scopeId in scopeIds.Where(s => !existing.Contains(s)))
            role.RoleScopes.Add(new RoleScope { RoleId = role.Id, ScopeId = scopeId });

        await db.SaveChangesAsync(ct);

        return await LoadWithScopes(db, id).AsNoTracking().FirstAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Les liens RoleScope sont supprimés en cascade par la base.
        var deleted = await db.Roles.Where(r => r.Id == id).ExecuteDeleteAsync(ct);
        return deleted > 0;
    }

    private static IQueryable<Role> LoadWithScopes(AppDbContext db, Guid id) =>
        db.Roles.Include(r => r.RoleScopes).ThenInclude(rs => rs.Scope).Where(r => r.Id == id);
}
