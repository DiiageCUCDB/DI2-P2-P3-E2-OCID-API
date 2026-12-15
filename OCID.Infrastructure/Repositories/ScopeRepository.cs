using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class ScopeRepository : IScopeRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public ScopeRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<List<Scope>> GetAllAsync(
        string? name = null,
        string? description = null,
        CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var query = db.Scopes.AsNoTracking();

        if (!string.IsNullOrEmpty(name))
            query = query.Where(s => s.Name.Contains(name));

        if (!string.IsNullOrEmpty(description))
            query = query.Where(s => s.Description!.Contains(description));

        return await query.OrderBy(s => s.Name).ToListAsync(ct);
    }

    public async Task<Scope?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Scopes.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<Scope> AddAsync(Scope scope, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Scopes.Add(scope);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsDuplicateKey(ex.InnerException))
        {
            throw new DuplicateNameException($"Le scope '{scope.Name}' existe déjà.", ex);
        }

        return scope;
    }

    public async Task<bool> UpdateAsync(Scope scope, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        try
        {
            return await db.Scopes
                .Where(s => s.Id == scope.Id)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(s => s.Name, scope.Name)
                    .SetProperty(s => s.Description, scope.Description), ct) > 0;
        }
        // ExecuteUpdate n'enveloppe pas l'erreur dans une DbUpdateException
        catch (SqlException ex) when (IsDuplicateKey(ex))
        {
            throw new DuplicateNameException($"Le scope '{scope.Name}' existe déjà.", ex);
        }
    }

    public async Task<bool> DeleteUnusedAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Les FK sont en cascade : sans ce filtre, la suppression retirerait silencieusement des droits
        return await db.Scopes
            .Where(s => s.Id == id
                        && !db.RoleScopes.Any(r => r.ScopeId == id)
                        && !db.UserScopes.Any(u => u.ScopeId == id)
                        && !db.ApplicationScopes.Any(a => a.ScopeId == id))
            .ExecuteDeleteAsync(ct) > 0;
    }

    // 2601 / 2627 : violation d'index unique / de contrainte unique (SQL Server)
    private static bool IsDuplicateKey(Exception? ex) => ex is SqlException { Number: 2601 or 2627 };
}
