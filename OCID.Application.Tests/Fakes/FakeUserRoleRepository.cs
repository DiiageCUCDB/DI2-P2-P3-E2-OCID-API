using OCID.Infrastructure.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;

namespace OCID.Application.Tests.Fakes;

internal sealed class FakeUserRoleRepository : IUserRoleRepository
{
    public HashSet<Guid> Users { get; } = [];
    public HashSet<Guid> Roles { get; } = [];
    public HashSet<(Guid UserId, Guid RoleId)> Assignments { get; } = [];
    public List<UserDto> QueryUsersResult { get; } = [];

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.Contains(userId));

    public Task<bool> RoleExistsAsync(Guid roleId, CancellationToken cancellationToken = default)
        => Task.FromResult(Roles.Contains(roleId));

    public Task<bool> IsAssignedAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
        => Task.FromResult(Assignments.Contains((userId, roleId)));

    public Task<Paged<UserDto>> QueryUsersAsync(
        Guid roleId, PageQuery query, CancellationToken cancellationToken = default)
    {
        var items = QueryUsersResult.Skip(query.Skip).Take(query.Take).ToArray();
        return Task.FromResult(new Paged<UserDto>(items, QueryUsersResult.Count, query.Skip, query.Take));
    }

    public Task AssignAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
    {
        Assignments.Add((userId, roleId));
        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
        => Task.FromResult(Assignments.Remove((userId, roleId)));
}