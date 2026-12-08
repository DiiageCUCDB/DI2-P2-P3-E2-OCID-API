using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Exceptions;
using OCID.Infrastructure.Repositories;

namespace OCID.Infrastructure.Tests.Repositories;

public sealed class ApplicationRepositoryTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private ApplicationRepository Repository() => new(_database.CreateContext());

    // ---------- arrange helpers ----------

    private Dictionary<string, Scope> SeedScopes(params string[] names)
    {
        using var db = _database.CreateContext();
        var scopes = names.Select(n => new Scope { Name = n }).ToList();
        db.Scopes.AddRange(scopes);
        db.SaveChanges();
        return scopes.ToDictionary(s => s.Name);
    }

    private Application SeedApplication(
        string name, string clientId, string[]? uris = null, Scope[]? scopes = null, string? secretHash = null)
    {
        using var db = _database.CreateContext();
        var app = new Application { Name = name, ClientId = clientId, ClientSecretHash = secretHash };
        app.RedirectUris = (uris ?? []).Select(u => new ApplicationRedirectUri { Uri = u }).ToList();
        app.AllowedScopes = (scopes ?? []).Select(s => new ApplicationScope { ScopeId = s.Id }).ToList();
        db.Applications.Add(app);
        db.SaveChanges();
        return app;
    }

    // ---------- QueryAsync ----------

    [Fact]
    public async Task Query_ReturnsPageSortedByName_WithScopesAndUris_AndTotal()
    {
        var scopes = SeedScopes("openid");
        SeedApplication("Zeta", "zeta", ["https://z.example/cb"], [scopes["openid"]]);
        SeedApplication("Alpha", "alpha");
        SeedApplication("Mid", "mid");

        var (items, total) = await Repository().QueryAsync(null, skip: 1, take: 2);

        Assert.Equal(3, total);
        Assert.Equal(new[] { "Mid", "Zeta" }, items.Select(a => a.Name).ToArray());
        var zeta = items[1];
        Assert.Equal("openid", Assert.Single(zeta.AllowedScopes).Scope.Name);
        Assert.Equal("https://z.example/cb", Assert.Single(zeta.RedirectUris).Uri);
    }

    [Fact]
    public async Task Query_FiltersOnNameOrClientId()
    {
        SeedApplication("Internal CRM", "internal-crm");
        SeedApplication("Dashboard", "crm-dashboard");
        SeedApplication("Other", "other");

        var (items, total) = await Repository().QueryAsync("crm", 0, 20);

        Assert.Equal(2, total);
        Assert.Equal(new[] { "Dashboard", "Internal CRM" }, items.Select(a => a.Name).ToArray());
    }

    // ---------- GetByIdAsync / GetScopesByNamesAsync ----------

    [Fact]
    public async Task GetById_ReturnsApplicationWithDetails_OrNull()
    {
        var scopes = SeedScopes("openid", "email");
        var app = SeedApplication("CRM", "crm", ["https://a.example/cb"], [scopes["openid"], scopes["email"]]);

        var found = await Repository().GetByIdAsync(app.Id);
        var missing = await Repository().GetByIdAsync(Guid.NewGuid());

        Assert.NotNull(found);
        Assert.Equal(new[] { "email", "openid" }, found!.AllowedScopes.Select(s => s.Scope.Name).Order().ToArray());
        Assert.Single(found.RedirectUris);
        Assert.Null(missing);
    }

    [Fact]
    public async Task GetScopesByNames_ReturnsOnlyKnownScopes()
    {
        SeedScopes("openid", "email", "profile");

        var found = await Repository().GetScopesByNamesAsync(["openid", "profile", "nope"]);

        Assert.Equal(new[] { "openid", "profile" }, found.Select(s => s.Name).Order().ToArray());
    }

    // ---------- AddAsync ----------

    [Fact]
    public async Task Add_PersistsApplicationScopesAndUris_AndReturnsItReloaded()
    {
        var scopes = SeedScopes("openid");

        var created = await Repository().AddAsync(
            new Application { Name = "CRM", ClientId = "crm", ClientSecretHash = "hash" },
            [scopes["openid"].Id],
            ["https://a.example/cb", "https://b.example/cb"]);

        Assert.Equal("openid", Assert.Single(created.AllowedScopes).Scope.Name);
        Assert.Equal(2, created.RedirectUris.Count);

        await using var db = _database.CreateContext();
        var stored = await db.Applications.SingleAsync();
        Assert.Equal("hash", stored.ClientSecretHash);
        Assert.Equal(2, await db.ApplicationRedirectUris.CountAsync());
    }

    [Fact]
    public async Task Add_ThrowsConflict_WhenClientIdAlreadyExists()
    {
        SeedApplication("First", "same-id");

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            Repository().AddAsync(new Application { Name = "Second", ClientId = "same-id" }, [], []));

        Assert.Contains("same-id", exception.Message);
        await using var db = _database.CreateContext();
        Assert.Equal(1, await db.Applications.CountAsync());
    }

    // ---------- UpdateAsync ----------

    [Fact]
    public async Task Update_ReplacesNameFirstPartyScopesAndUris_KeepsUnchangedLinks_AndBumpsUpdatedAt()
    {
        var scopes = SeedScopes("openid", "email", "profile");
        var app = SeedApplication("Old", "crm",
            ["https://keep.example/cb", "https://drop.example/cb"],
            [scopes["openid"], scopes["email"]],
            secretHash: "hash");

        var updated = await Repository().UpdateAsync(
            app.Id, "New", isFirstParty: true,
            [scopes["openid"].Id, scopes["profile"].Id],
            ["https://keep.example/cb", "https://add.example/cb"]);

        Assert.NotNull(updated);
        Assert.Equal("New", updated!.Name);
        Assert.True(updated.IsFirstParty);
        Assert.Equal("crm", updated.ClientId);
        Assert.Equal("hash", updated.ClientSecretHash);
        Assert.True(updated.UpdatedAt > app.UpdatedAt);
        Assert.Equal(new[] { "openid", "profile" }, updated.AllowedScopes.Select(s => s.Scope.Name).Order().ToArray());
        Assert.Equal(new[] { "https://add.example/cb", "https://keep.example/cb" },
            updated.RedirectUris.Select(u => u.Uri).Order().ToArray());

        await using var db = _database.CreateContext();
        Assert.Equal(2, await db.ApplicationRedirectUris.CountAsync());
        Assert.Equal(2, await db.ApplicationScopes.CountAsync());
    }

    [Fact]
    public async Task Update_WithEmptySets_RemovesAllScopesAndUris()
    {
        var scopes = SeedScopes("openid");
        var app = SeedApplication("App", "app", ["https://a.example/cb"], [scopes["openid"]]);

        var updated = await Repository().UpdateAsync(app.Id, "App", false, [], []);

        Assert.Empty(updated!.AllowedScopes);
        Assert.Empty(updated.RedirectUris);
    }

    [Fact]
    public async Task Update_ReturnsNull_WhenApplicationDoesNotExist()
    {
        var updated = await Repository().UpdateAsync(Guid.NewGuid(), "x", false, [], []);

        Assert.Null(updated);
    }

    [Fact]
    public async Task Update_ThrowsConflict_WhenConcurrentModificationsExhaustRetries()
    {
        var app = SeedApplication("App", "app");
        var interceptor = new SaveInterceptor(_ => throw new DbUpdateConcurrencyException("row changed"));
        var repository = new ApplicationRepository(_database.CreateContext(interceptor));

        var exception = await Assert.ThrowsAsync<ConflictException>(
            () => repository.UpdateAsync(app.Id, "New", false, [], []));

        Assert.IsType<DbUpdateConcurrencyException>(exception.InnerException);
        Assert.Equal(3, interceptor.Calls);
    }

    [Fact]
    public async Task Update_Retries_WhenAnotherRequestInsertedTheSameScopeLink()
    {
        var scopes = SeedScopes("openid");
        var app = SeedApplication("App", "app");
        // Premier essai : une autre requête insère le même lien juste avant notre écriture (clé primaire en double).
        var interceptor = new SaveInterceptor(calls =>
        {
            if (calls > 1) return;
            using var other = _database.CreateContext();
            other.ApplicationScopes.Add(new ApplicationScope { ApplicationId = app.Id, ScopeId = scopes["openid"].Id });
            other.SaveChanges();
        });
        var repository = new ApplicationRepository(_database.CreateContext(interceptor), IsSqliteDuplicateScopeLink);

        var updated = await repository.UpdateAsync(app.Id, "New", false, [scopes["openid"].Id], []);

        Assert.Equal("New", updated!.Name);
        Assert.Equal("openid", Assert.Single(updated.AllowedScopes).Scope.Name);
        Assert.Equal(2, interceptor.Calls);
    }

    [Fact]
    public async Task Update_DoesNotReportConflict_WhenScopeNoLongerExists()
    {
        var app = SeedApplication("App", "app");

        // Scope supprimé entre la validation du service et l'écriture : erreur de clé étrangère, pas de concurrence.
        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => Repository().UpdateAsync(app.Id, "New", false, [Guid.NewGuid()], []));

        Assert.IsNotType<DbUpdateConcurrencyException>(exception);
        await using var db = _database.CreateContext();
        Assert.Equal("App", (await db.Applications.SingleAsync()).Name);
    }

    [Fact]
    public async Task Update_DoesNotRetry_WhenLinkWasInsertedConcurrentlyButAnotherScopeWasDeleted()
    {
        var scopes = SeedScopes("openid", "email");
        var app = SeedApplication("App", "app");
        // Une autre requête insère le lien "openid" pendant qu'une troisième supprime le scope "email" :
        // l'échec peut venir de la clé étrangère, ce n'est pas une simple course sur le lien.
        var interceptor = new SaveInterceptor(_ =>
        {
            using var other = _database.CreateContext();
            other.ApplicationScopes.Add(new ApplicationScope { ApplicationId = app.Id, ScopeId = scopes["openid"].Id });
            other.Scopes.Remove(other.Scopes.Single(s => s.Name == "email"));
            other.SaveChanges();
        });
        var repository = new ApplicationRepository(_database.CreateContext(interceptor), IsSqliteDuplicateScopeLink);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.UpdateAsync(
            app.Id, "New", false, [scopes["openid"].Id, scopes["email"].Id], []));

        Assert.IsNotType<DbUpdateConcurrencyException>(exception);
        Assert.Equal(1, interceptor.Calls);
    }

    [Fact]
    public async Task Update_DoesNotRetry_UnrelatedDatabaseError_EvenIfLinkWasInsertedConcurrently()
    {
        var scopes = SeedScopes("openid");
        var app = SeedApplication("App", "app");
        // Le lien demandé existe déjà (autre requête), mais l'échec vient d'ailleurs : pas de nouvel essai.
        var interceptor = new SaveInterceptor(_ =>
        {
            using (var other = _database.CreateContext())
            {
                other.ApplicationScopes.Add(new ApplicationScope { ApplicationId = app.Id, ScopeId = scopes["openid"].Id });
                other.SaveChanges();
            }
            throw new DbUpdateException("unrelated failure");
        });
        var repository = new ApplicationRepository(_database.CreateContext(interceptor), IsSqliteDuplicateScopeLink);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => repository.UpdateAsync(app.Id, "New", false, [scopes["openid"].Id], []));

        Assert.Equal("unrelated failure", exception.Message);
        Assert.Equal(1, interceptor.Calls);
    }

    [Fact]
    public void SqlServerClassifier_IgnoresErrorsThatAreNotSqlServerDuplicateKeys()
    {
        Assert.False(ApplicationRepository.IsSqlServerDuplicateScopeLink(new DbUpdateException("x")));
        Assert.False(ApplicationRepository.IsSqlServerDuplicateScopeLink(
            new DbUpdateException("x", new InvalidOperationException("ApplicationScopes"))));
    }

    /// <summary>Équivalent SQLite de la détection SQL Server : clé primaire en double sur ApplicationScopes.</summary>
    private static bool IsSqliteDuplicateScopeLink(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 } sqlite
        && sqlite.Message.Contains("ApplicationScopes", StringComparison.Ordinal);

    /// <summary>Exécute <c>onSaving</c> (avec le numéro d'appel) avant chaque <c>SaveChanges</c>.</summary>
    private sealed class SaveInterceptor(Action<int> onSaving) : SaveChangesInterceptor
    {
        public int Calls { get; private set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            onSaving(++Calls);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    // ---------- UpdateSecretHashAsync ----------

    [Fact]
    public async Task UpdateSecretHash_ReplacesHash_AndReturnsApplication_OrNullWhenMissing()
    {
        var app = SeedApplication("CRM", "crm", secretHash: "old");

        var updated = await Repository().UpdateSecretHashAsync(app.Id, "new");
        var missing = await Repository().UpdateSecretHashAsync(Guid.NewGuid(), "new");

        Assert.Equal("new", updated!.ClientSecretHash);
        Assert.Null(missing);
    }

    // ---------- DeleteAsync ----------

    [Fact]
    public async Task Delete_RemovesApplication_AndCascadesToScopesUrisAndTokens()
    {
        var scopes = SeedScopes("openid");
        var app = SeedApplication("CRM", "crm", ["https://a.example/cb"], [scopes["openid"]]);
        await using (var db = _database.CreateContext())
        {
            var user = new User { Email = "u@ocid.test", PasswordHash = "x" };
            db.Users.Add(user);
            db.Tokens.Add(new Token
            {
                UserId = user.Id, ApplicationId = app.Id, Jti = "jti", TokenType = "access", Scope = "openid",
                IssuedAt = DateTimeOffset.UtcNow, ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
            });
            await db.SaveChangesAsync();
        }

        var deleted = await Repository().DeleteAsync(app.Id);

        Assert.True(deleted);
        await using var check = _database.CreateContext();
        Assert.Equal(0, await check.Applications.CountAsync());
        Assert.Equal(0, await check.ApplicationScopes.CountAsync());
        Assert.Equal(0, await check.ApplicationRedirectUris.CountAsync());
        Assert.Equal(0, await check.Tokens.CountAsync());
        Assert.Equal(1, await check.Scopes.CountAsync());
    }

    [Fact]
    public async Task Delete_ReturnsFalse_WhenApplicationDoesNotExist()
        => Assert.False(await Repository().DeleteAsync(Guid.NewGuid()));
}
