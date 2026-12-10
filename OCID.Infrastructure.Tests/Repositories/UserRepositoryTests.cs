using Microsoft.EntityFrameworkCore;
using OCID.Domain.Dto;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Repositories;

namespace OCID.Infrastructure.Tests.Repositories;

public sealed class UserRepositoryTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private UserRepository Repository() => new(new TestDbContextFactory(_database));

    private async Task<(User User, Dictionary<string, Scope> Scopes)> SeedUserAsync(
        string email,
        params string[] scopeNames)
    {
        await using var db = _database.CreateContext();
        var user = new User { Email = email, PasswordHash = "hash" };
        var scopes = scopeNames.Select(name => new Scope { Name = name }).ToList();
        db.Users.Add(user);
        db.Scopes.AddRange(scopes);
        await db.SaveChangesAsync();

        return (user, scopes.ToDictionary(scope => scope.Name));
    }

    [Fact]
    public async Task GetByIdAndGetAll_ReturnUsersWithScopeNames()
    {
        var (user, scopes) = await SeedUserAsync("user@ocid.test", "openid", "email");
        await using (var db = _database.CreateContext())
        {
            db.UserScopes.AddRange(scopes.Values.Select(scope => new UserScope
            {
                UserId = user.Id,
                ScopeId = scope.Id
            }));
            await db.SaveChangesAsync();
        }

        var byId = await Repository().GetByIdAsync(user.Id);
        var page = await Repository().GetAllAsync(new PageQuery());

        Assert.Equal(new[] { "email", "openid" }, byId!.UserScopes.Select(link => link.Scope.Name).Order().ToArray());
        Assert.Equal(new[] { "email", "openid" }, page.Items.Single().UserScopes.Select(link => link.Scope.Name).Order().ToArray());
    }

    [Fact]
    public async Task Update_ReplacesUserDetailsAndScopeGrants()
    {
        var (user, scopes) = await SeedUserAsync("user@ocid.test", "openid", "email", "profile");
        await using (var db = _database.CreateContext())
        {
            db.UserScopes.AddRange(new[] { scopes["openid"], scopes["email"] }.Select(scope => new UserScope
            {
                UserId = user.Id,
                ScopeId = scope.Id
            }));
            await db.SaveChangesAsync();
        }

        var updated = await Repository().UpdateAsync(
            user.Id,
            "updated@ocid.test",
            true,
            [scopes["openid"].Id, scopes["profile"].Id],
            null);

        Assert.Equal("updated@ocid.test", updated!.Email);
        Assert.True(updated.IsDisabled);
        Assert.Equal(new[] { "openid", "profile" }, updated.UserScopes.Select(link => link.Scope.Name).Order().ToArray());
        await using var verify = _database.CreateContext();
        Assert.Equal(2, await verify.UserScopes.CountAsync(link => link.UserId == user.Id));
    }

    [Fact]
    public async Task Update_ReturnsNull_WhenUserDoesNotExist()
        => Assert.Null(await Repository().UpdateAsync(Guid.NewGuid(), "missing@ocid.test", false, [], null));

    private sealed class TestDbContextFactory(SqliteDatabase database) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => database.CreateContext();

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(CreateDbContext());
    }
}