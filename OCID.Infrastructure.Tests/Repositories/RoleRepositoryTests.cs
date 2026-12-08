using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Exceptions;
using OCID.Infrastructure.Repositories;

namespace OCID.Infrastructure.Tests.Repositories;

public sealed class RoleRepositoryTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private RoleRepository Repository() => new(_database.CreateContext());

    private Dictionary<string, Scope> SeedScopes(params string[] names)
    {
        using var db = _database.CreateContext();
        var scopes = names.Select(n => new Scope { Name = n }).ToList();
        db.Scopes.AddRange(scopes);
        db.SaveChanges();
        return scopes.ToDictionary(s => s.Name);
    }

    private Role SeedRole(string name, string? description = null, params Scope[] scopes)
    {
        using var db = _database.CreateContext();
        var role = new Role { Name = name, Description = description };
        role.RoleScopes = scopes.Select(s => new RoleScope { ScopeId = s.Id }).ToList();
        db.Roles.Add(role);
        db.SaveChanges();
        return role;
    }

    // ---------- QueryAsync ----------

    [Fact]
    public async Task Query_ReturnsPageSortedByName_WithScopes_AndTotal()
    {
        var scopes = SeedScopes("openid");
        SeedRole("user", null, scopes["openid"]);
        SeedRole("admin");
        SeedRole("support");

        var (items, total) = await Repository().QueryAsync(null, skip: 1, take: 2);

        Assert.Equal(3, total);
        Assert.Equal(new[] { "support", "user" }, items.Select(r => r.Name).ToArray());
        Assert.Equal("openid", Assert.Single(items[1].RoleScopes).Scope.Name);
    }

    [Fact]
    public async Task Query_FiltersOnNameOrDescription()
    {
        SeedRole("admin", "Full access");
        SeedRole("support", "Helps the admin team");
        SeedRole("user", "Standard");

        var (items, total) = await Repository().QueryAsync("admin", 0, 20);

        Assert.Equal(2, total);
        Assert.Equal(new[] { "admin", "support" }, items.Select(r => r.Name).ToArray());
    }

    // ---------- lookups ----------

    [Fact]
    public async Task GetById_ReturnsRoleWithScopes_OrNull()
    {
        var scopes = SeedScopes("openid");
        var role = SeedRole("admin", null, scopes["openid"]);

        var found = await Repository().GetByIdAsync(role.Id);
        var missing = await Repository().GetByIdAsync(Guid.NewGuid());

        Assert.Equal("openid", Assert.Single(found!.RoleScopes).Scope.Name);
        Assert.Null(missing);
    }

    [Fact]
    public async Task NameExists_HonoursExcludedId()
    {
        var role = SeedRole("admin");

        Assert.True(await Repository().NameExistsAsync("admin"));
        Assert.False(await Repository().NameExistsAsync("admin", role.Id));
        Assert.False(await Repository().NameExistsAsync("other"));
    }

    [Fact]
    public async Task GetScopesByNames_ReturnsOnlyKnownScopes()
    {
        SeedScopes("openid", "email");

        var found = await Repository().GetScopesByNamesAsync(["email", "nope"]);

        Assert.Equal("email", Assert.Single(found).Name);
    }

    [Fact]
    public async Task HasUsers_IsTrueOnlyWhenARoleIsAssigned()
    {
        var assigned = SeedRole("admin");
        var free = SeedRole("unused");
        await using (var db = _database.CreateContext())
        {
            var user = new User { Email = "u@ocid.test", PasswordHash = "x" };
            db.Users.Add(user);
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = assigned.Id });
            await db.SaveChangesAsync();
        }

        Assert.True(await Repository().HasUsersAsync(assigned.Id));
        Assert.False(await Repository().HasUsersAsync(free.Id));
    }

    // ---------- AddAsync ----------

    [Fact]
    public async Task Add_PersistsRoleAndScopes_AndReturnsItReloaded()
    {
        var scopes = SeedScopes("openid", "email");

        var created = await Repository().AddAsync(
            new Role { Name = "editor", Description = "Edits" }, [scopes["openid"].Id, scopes["email"].Id]);

        Assert.Equal("editor", created.Name);
        Assert.Equal(new[] { "email", "openid" }, created.RoleScopes.Select(s => s.Scope.Name).Order().ToArray());
    }

    [Fact]
    public async Task Add_ThrowsConflict_WhenNameAlreadyExists()
    {
        SeedRole("admin");

        await Assert.ThrowsAsync<ConflictException>(() => Repository().AddAsync(new Role { Name = "admin" }, []));

        await using var db = _database.CreateContext();
        Assert.Equal(1, await db.Roles.CountAsync());
    }

    // ---------- UpdateAsync ----------

    [Fact]
    public async Task Update_ReplacesNameDescriptionAndScopes()
    {
        var scopes = SeedScopes("openid", "email", "profile");
        var role = SeedRole("old", "Old", scopes["openid"], scopes["email"]);

        var updated = await Repository().UpdateAsync(
            role.Id, "new", "New", [scopes["openid"].Id, scopes["profile"].Id]);

        Assert.Equal("new", updated!.Name);
        Assert.Equal("New", updated.Description);
        Assert.Equal(new[] { "openid", "profile" }, updated.RoleScopes.Select(s => s.Scope.Name).Order().ToArray());
        await using var db = _database.CreateContext();
        Assert.Equal(2, await db.RoleScopes.CountAsync());
    }

    [Fact]
    public async Task Update_ReturnsNull_WhenRoleDoesNotExist()
        => Assert.Null(await Repository().UpdateAsync(Guid.NewGuid(), "x", null, []));

    [Fact]
    public async Task Update_ThrowsConflict_WhenNameBelongsToAnotherRole()
    {
        SeedRole("admin");
        var other = SeedRole("support");

        await Assert.ThrowsAsync<ConflictException>(() => Repository().UpdateAsync(other.Id, "admin", null, []));

        await using var db = _database.CreateContext();
        Assert.Equal("support", (await db.Roles.SingleAsync(r => r.Id == other.Id)).Name);
    }

    // ---------- DeleteAsync ----------

    [Fact]
    public async Task Delete_RemovesRoleAndItsScopeLinks_OrReturnsFalse()
    {
        var scopes = SeedScopes("openid");
        var role = SeedRole("temp", null, scopes["openid"]);

        Assert.True(await Repository().DeleteAsync(role.Id));
        Assert.False(await Repository().DeleteAsync(role.Id));

        await using var db = _database.CreateContext();
        Assert.Equal(0, await db.Roles.CountAsync());
        Assert.Equal(0, await db.RoleScopes.CountAsync());
        Assert.Equal(1, await db.Scopes.CountAsync());
    }
}
