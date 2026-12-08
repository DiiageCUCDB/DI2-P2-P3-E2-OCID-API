using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Tests.Fakes;

/// <summary>Dépôt de rôles en mémoire, pour tester <c>RoleService</c> sans base de données.</summary>
internal sealed class FakeRoleRepository : IRoleRepository
{
    public List<Role> Roles { get; } = [];
    public List<Scope> Scopes { get; } = [];
    public HashSet<Guid> RolesWithUsers { get; } = [];

    public string? LastSearch { get; private set; }
    public int LastSkip { get; private set; }
    public int LastTake { get; private set; }
    public Exception? AddException { get; set; }
    public Exception? UpdateException { get; set; }

    public Scope AddScope(string name)
    {
        var scope = new Scope { Name = name };
        Scopes.Add(scope);
        return scope;
    }

    public Role AddRole(string name, string? description = null, params Scope[] scopes)
    {
        var role = new Role { Name = name, Description = description };
        role.RoleScopes = scopes.Select(s => new RoleScope { RoleId = role.Id, ScopeId = s.Id, Scope = s }).ToList();
        Roles.Add(role);
        return role;
    }

    public Task<(IReadOnlyList<Role> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken cancellationToken = default)
    {
        LastSearch = search;
        LastSkip = skip;
        LastTake = take;

        var filtered = Roles
            .Where(r => search is null
                || r.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || (r.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
            .OrderBy(r => r.Name, StringComparer.Ordinal)
            .ToList();

        IReadOnlyList<Role> page = filtered.Skip(skip).Take(take).ToList();
        return Task.FromResult((page, filtered.Count));
    }

    public Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Roles.FirstOrDefault(r => r.Id == id));

    public Task<bool> NameExistsAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
        => Task.FromResult(Roles.Any(r => r.Name == name && r.Id != excludeId));

    public Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
        IReadOnlyCollection<string> names, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Scope>>(Scopes.Where(s => names.Contains(s.Name)).ToList());

    public Task<bool> HasUsersAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(RolesWithUsers.Contains(id));

    public Task<Role> AddAsync(Role role, IReadOnlyCollection<Guid> scopeIds, CancellationToken cancellationToken = default)
    {
        if (AddException is not null) throw AddException;

        role.RoleScopes = LinkScopes(role.Id, scopeIds);
        Roles.Add(role);
        return Task.FromResult(role);
    }

    public Task<Role?> UpdateAsync(
        Guid id, string name, string? description, IReadOnlyCollection<Guid> scopeIds,
        CancellationToken cancellationToken = default)
    {
        if (UpdateException is not null) throw UpdateException;

        var role = Roles.FirstOrDefault(r => r.Id == id);
        if (role is null) return Task.FromResult<Role?>(null);

        role.Name = name;
        role.Description = description;
        role.RoleScopes = LinkScopes(id, scopeIds);
        return Task.FromResult<Role?>(role);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Roles.RemoveAll(r => r.Id == id) > 0);

    private List<RoleScope> LinkScopes(Guid roleId, IReadOnlyCollection<Guid> scopeIds) =>
        scopeIds
            .Select(scopeId => new RoleScope
            {
                RoleId = roleId,
                ScopeId = scopeId,
                Scope = Scopes.Single(s => s.Id == scopeId),
            })
            .ToList();
}
