using OCID.Domain.Dto;
using OCID.Domain.Dto.User;

namespace OCID.Infrastructure.Interfaces;

public interface IUserRoleRepository
{
    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> RoleExistsAsync(Guid roleId, CancellationToken cancellationToken = default);

    Task<bool> IsAssignedAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);

    Task<Paged<UserDto>> QueryUsersAsync(Guid roleId, PageQuery query, CancellationToken cancellationToken = default);

    Task AssignAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);
}