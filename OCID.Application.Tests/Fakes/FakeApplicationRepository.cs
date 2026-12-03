using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Exceptions;
using OCID.Infrastructure.Interfaces;
using ApplicationEntity = OCID.Infrastructure.Entities.Application;

namespace OCID.Application.Tests.Fakes;

/// <summary>Dépôt d'applications en mémoire, pour tester <c>ApplicationService</c> sans base de données.</summary>
internal sealed class FakeApplicationRepository : IApplicationRepository
{
    public List<ApplicationEntity> Applications { get; } = [];
    public List<Scope> Scopes { get; } = [];

    public string? LastSearch { get; private set; }
    public Exception? AddException { get; set; }
    public Exception? UpdateException { get; set; }

    /// <summary>Simule une suppression concurrente entre la lecture du service et l'écriture.</summary>
    public bool VanishOnWrite { get; set; }

    public Scope AddScope(string name)
    {
        var scope = new Scope { Name = name };
        Scopes.Add(scope);
        return scope;
    }

    public ApplicationEntity AddApplication(
        string name, string? secretHash = null, string[]? redirectUris = null, params Scope[] scopes)
    {
        var app = new ApplicationEntity
        {
            Name = name,
            ClientId = Guid.NewGuid().ToString("N"),
            ClientSecretHash = secretHash,
        };
        app.AllowedScopes = scopes
            .Select(s => new ApplicationScope { ApplicationId = app.Id, ScopeId = s.Id, Scope = s })
            .ToList();
        app.RedirectUris = (redirectUris ?? [])
            .Select(u => new ApplicationRedirectUri { ApplicationId = app.Id, Uri = u })
            .ToList();
        Applications.Add(app);
        return app;
    }

    public Task<(IReadOnlyList<ApplicationEntity> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken cancellationToken = default)
    {
        LastSearch = search;

        var filtered = Applications
            .Where(a => search is null
                || a.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || a.ClientId.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.Name, StringComparer.Ordinal)
            .ToList();

        IReadOnlyList<ApplicationEntity> page = filtered.Skip(skip).Take(take).ToList();
        return Task.FromResult((page, filtered.Count));
    }

    public Task<ApplicationEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Applications.FirstOrDefault(a => a.Id == id));

    public Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
        IReadOnlyCollection<string> names, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Scope>>(Scopes.Where(s => names.Contains(s.Name)).ToList());

    public Task<ApplicationEntity> AddAsync(
        ApplicationEntity application, IReadOnlyCollection<Guid> scopeIds, IReadOnlyCollection<string> redirectUris,
        CancellationToken cancellationToken = default)
    {
        if (AddException is not null) throw AddException;
        if (Applications.Any(a => a.ClientId == application.ClientId))
            throw new ConflictException("duplicate client id");

        application.AllowedScopes = LinkScopes(application.Id, scopeIds);
        application.RedirectUris = LinkUris(application.Id, redirectUris);
        Applications.Add(application);
        return Task.FromResult(application);
    }

    public Task<ApplicationEntity?> UpdateAsync(
        Guid id, string name, bool isFirstParty, IReadOnlyCollection<Guid> scopeIds,
        IReadOnlyCollection<string> redirectUris, CancellationToken cancellationToken = default)
    {
        if (UpdateException is not null) throw UpdateException;

        var app = Find(id);
        if (app is null) return Task.FromResult<ApplicationEntity?>(null);

        app.Name = name;
        app.IsFirstParty = isFirstParty;
        app.AllowedScopes = LinkScopes(id, scopeIds);
        app.RedirectUris = LinkUris(id, redirectUris);
        app.UpdatedAt = DateTimeOffset.UtcNow;
        return Task.FromResult<ApplicationEntity?>(app);
    }

    public Task<ApplicationEntity?> UpdateSecretHashAsync(
        Guid id, string secretHash, CancellationToken cancellationToken = default)
    {
        var app = Find(id);
        if (app is not null)
        {
            app.ClientSecretHash = secretHash;
            app.UpdatedAt = DateTimeOffset.UtcNow;
        }
        return Task.FromResult(app);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Applications.RemoveAll(a => a.Id == id) > 0);

    private ApplicationEntity? Find(Guid id)
    {
        if (VanishOnWrite) Applications.RemoveAll(a => a.Id == id);
        return Applications.FirstOrDefault(a => a.Id == id);
    }

    private List<ApplicationScope> LinkScopes(Guid applicationId, IReadOnlyCollection<Guid> scopeIds) =>
        scopeIds
            .Select(scopeId => new ApplicationScope
            {
                ApplicationId = applicationId,
                ScopeId = scopeId,
                Scope = Scopes.Single(s => s.Id == scopeId),
            })
            .ToList();

    private static List<ApplicationRedirectUri> LinkUris(Guid applicationId, IReadOnlyCollection<string> uris) =>
        uris.Select(u => new ApplicationRedirectUri { ApplicationId = applicationId, Uri = u }).ToList();
}
