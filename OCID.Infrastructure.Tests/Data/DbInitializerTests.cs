using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Tests.Repositories;

namespace OCID.Infrastructure.Tests.Data;

public sealed class DbInitializerTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task SeedAsync_CreatesConfiguredApplicationWithoutOverlordSettings()
    {
        using var db = _database.CreateContext();
        var application = new SeedApplicationOptions
        {
            Name = "Argus",
            ClientSecret = "change-me-too",
            RedirectUris = ["https://localhost:5173/"],
        };

        await DbInitializer.SeedAsync(
            db,
            secret => $"hashed:{secret}",
            application: application,
            includeFakeData: false);

        await DbInitializer.SeedAsync(
            db,
            secret => $"hashed:{secret}",
            application: application,
            includeFakeData: false);

        var seeded = await db.Applications
            .Include(app => app.AllowedScopes)
            .ThenInclude(link => link.Scope)
            .Include(app => app.RedirectUris)
            .SingleAsync();

        Assert.Equal("Argus", seeded.Name);
        Assert.Matches("^[0-9a-f]{32}$", seeded.ClientId);
        Assert.Equal("hashed:change-me-too", seeded.ClientSecretHash);
        Assert.False(seeded.IsFirstParty);
        Assert.Equal(
            new[] { "https://localhost:5173/" },
            seeded.RedirectUris.Select(uri => uri.Uri).ToArray());
        Assert.Equal(
            new[] { "account:read", "admin:delete", "admin:read", "admin:write" },
            seeded.AllowedScopes.Select(link => link.Scope.Name).Order().ToArray());
        Assert.Empty(await db.Users.ToListAsync());
    }

    [Fact]
    public async Task SeedAsync_AddsMissingReferenceScopesWhenScopesAlreadyExist()
    {
        using var db = _database.CreateContext();
        db.Scopes.Add(new() { Name = "custom:scope" });
        await db.SaveChangesAsync();

        await DbInitializer.SeedAsync(db, secret => secret, includeFakeData: false);

        var scopeNames = await db.Scopes.Select(scope => scope.Name).ToListAsync();

        Assert.Contains("custom:scope", scopeNames);
        Assert.Contains("admin:read", scopeNames);
        Assert.Contains("admin:write", scopeNames);
        Assert.Contains("admin:delete", scopeNames);
        Assert.Contains("account:read", scopeNames);
    }
}