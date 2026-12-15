using OCID.Application.Common;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;

namespace OCID.Application.Interfaces;

public interface IUserRoleService
{
    Task<ServiceResult<Paged<UserDto>>> QueryUsersAsync(
        Guid roleId, PageQuery query, CancellationToken cancellationToken = default);

    Task<ServiceResult> AssignAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);

    Task<ServiceResult> RemoveAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);
}