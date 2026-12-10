using Microsoft.EntityFrameworkCore;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public sealed class UserRoleRepository(AppDbContext db) : IUserRoleRepository
{
    public Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default)
        => db.Users.AnyAsync(user => user.Id == userId, cancellationToken);

    public Task<bool> RoleExistsAsync(Guid roleId, CancellationToken cancellationToken = default)
        => db.Roles.AnyAsync(role => role.Id == roleId, cancellationToken);

    public Task<bool> IsAssignedAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
        => db.UserRoles.AnyAsync(
            assignment => assignment.UserId == userId && assignment.RoleId == roleId,
            cancellationToken);

    public async Task<Paged<UserDto>> QueryUsersAsync(
        Guid roleId, PageQuery query, CancellationToken cancellationToken = default)
    {
        var users = db.Users.AsNoTracking()
            .Where(user => user.UserRoles.Any(assignment => assignment.RoleId == roleId));

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var search = query.Q.Trim();
            users = users.Where(user => user.Email.Contains(search) || user.Id.ToString().Contains(search));
        }

        var total = await users.CountAsync(cancellationToken);
        var page = await users
            .OrderBy(user => user.Email)
            .Include(user => user.UserScopes).ThenInclude(userScope => userScope.Scope)
            .Skip(query.Skip)
            .Take(query.Take)
            .ToListAsync(cancellationToken);
        var items = page.Select(user => new UserDto(
            user.Id,
            user.Email,
            user.IsDisabled,
            user.CreatedAt,
            user.UpdatedAt,
            user.UserScopes.Select(userScope => userScope.Scope.Name).OrderBy(name => name).ToArray()))
            .ToArray();

        return new Paged<UserDto>(items, total, query.Skip, query.Take);
    }

    public async Task AssignAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
    {
        if (await IsAssignedAsync(userId, roleId, cancellationToken)) return;

        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();

            // Concurrent PUT requests can race to insert the same composite key. Treat the winner as success.
            if (await IsAssignedAsync(userId, roleId, cancellationToken)) return;
            throw;
        }
    }

    public async Task<bool> RemoveAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
        => await db.UserRoles
            .Where(assignment => assignment.UserId == userId && assignment.RoleId == roleId)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}