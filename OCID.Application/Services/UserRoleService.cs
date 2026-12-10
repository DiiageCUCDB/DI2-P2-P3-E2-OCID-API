using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

public sealed class UserRoleService(IUserRoleRepository userRoles) : IUserRoleService
{
    public async Task<ServiceResult<Paged<UserDto>>> QueryUsersAsync(
        Guid roleId, PageQuery query, CancellationToken cancellationToken = default)
    {
        if (!await userRoles.RoleExistsAsync(roleId, cancellationToken))
            return ServiceResult<Paged<UserDto>>.NotFound($"Role '{roleId}' not found.");

        return ServiceResult<Paged<UserDto>>.Ok(
            await userRoles.QueryUsersAsync(roleId, query, cancellationToken));
    }

    public async Task<ServiceResult> AssignAsync(
        Guid userId, Guid roleId, CancellationToken cancellationToken = default)
    {
        if (!await userRoles.UserExistsAsync(userId, cancellationToken))
            return ServiceResult.NotFound($"User '{userId}' not found.");

        if (!await userRoles.RoleExistsAsync(roleId, cancellationToken))
            return ServiceResult.NotFound($"Role '{roleId}' not found.");

        await userRoles.AssignAsync(userId, roleId, cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemoveAsync(
        Guid userId, Guid roleId, CancellationToken cancellationToken = default)
    {
        if (!await userRoles.UserExistsAsync(userId, cancellationToken))
            return ServiceResult.NotFound($"User '{userId}' not found.");

        if (!await userRoles.RoleExistsAsync(roleId, cancellationToken))
            return ServiceResult.NotFound($"Role '{roleId}' not found.");

        await userRoles.RemoveAsync(userId, roleId, cancellationToken);
        return ServiceResult.Success();
    }
}