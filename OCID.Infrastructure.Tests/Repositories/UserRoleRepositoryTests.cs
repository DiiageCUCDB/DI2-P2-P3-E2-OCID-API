using Microsoft.EntityFrameworkCore;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Repositories;

namespace OCID.Infrastructure.Tests.Repositories;

public sealed class UserRoleRepositoryTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Assign_PersistsRoleAssignment_AndIsIdempotent()
    {
        var (userId, roleId) = await SeedUserAndRoleAsync();
        var repository = new UserRoleRepository(_database.CreateContext());

        await repository.AssignAsync(userId, roleId);
        await repository.AssignAsync(userId, roleId);

        Assert.True(await repository.IsAssignedAsync(userId, roleId));
        await using var db = _database.CreateContext();
        Assert.Equal(1, await db.UserRoles.CountAsync());
    }

    [Fact]
    public async Task Remove_DeletesAssignment_AndReturnsFalseWhenAlreadyRemoved()
    {
        var (userId, roleId) = await SeedUserAndRoleAsync();
        var repository = new UserRoleRepository(_database.CreateContext());
        await repository.AssignAsync(userId, roleId);

        Assert.True(await repository.RemoveAsync(userId, roleId));
        Assert.False(await repository.RemoveAsync(userId, roleId));

        await using var db = _database.CreateContext();
        Assert.Empty(await db.UserRoles.ToListAsync());
    }

    [Fact]
    public async Task ExistenceChecks_ReflectStoredUsersAndRoles()
    {
        var (userId, roleId) = await SeedUserAndRoleAsync();
        var repository = new UserRoleRepository(_database.CreateContext());

        Assert.True(await repository.UserExistsAsync(userId));
        Assert.True(await repository.RoleExistsAsync(roleId));
        Assert.False(await repository.UserExistsAsync(Guid.NewGuid()));
        Assert.False(await repository.RoleExistsAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task QueryUsers_ReturnsOnlyAssignedUsers_AndAppliesSearchAndPaging()
    {
        var (userId, roleId) = await SeedUserAndRoleAsync();
        var repository = new UserRoleRepository(_database.CreateContext());
        await repository.AssignAsync(userId, roleId);

        var page = await repository.QueryUsersAsync(roleId, new PageQuery(q: "user@", take: 1));
        var emptyPage = await repository.QueryUsersAsync(roleId, new PageQuery(q: "missing"));

        Assert.Equal(1, page.Total);
        Assert.Equal(userId, Assert.Single(page.Items).Id);
        Assert.Equal(1, page.Take);
        Assert.Empty(emptyPage.Items);
        Assert.Equal(0, emptyPage.Total);
    }

    private async Task<(Guid UserId, Guid RoleId)> SeedUserAndRoleAsync()
    {
        await using var db = _database.CreateContext();
        var user = new User { Email = "user@ocid.test", PasswordHash = "hash" };
        var role = new Role { Name = "admin" };
        db.AddRange(user, role);
        await db.SaveChangesAsync();
        return (user.Id, role.Id);
    }
}