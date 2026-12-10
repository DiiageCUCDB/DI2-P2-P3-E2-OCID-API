using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;

namespace OCID.Api.Tests.Fakes;

internal sealed class FakeUserRoleService : IUserRoleService
{
    public ServiceResult<Paged<UserDto>> QueryResult { get; set; } =
        ServiceResult<Paged<UserDto>>.Ok(new Paged<UserDto>([], 0, 0, PageQuery.DefaultTake));
    public ServiceResult AssignResult { get; set; } = ServiceResult.Success();
    public ServiceResult RemoveResult { get; set; } = ServiceResult.Success();
    public Guid? LastUserId { get; private set; }
    public Guid? LastRoleId { get; private set; }
    public PageQuery? LastQuery { get; private set; }

    public Task<ServiceResult<Paged<UserDto>>> QueryUsersAsync(
        Guid roleId, PageQuery query, CancellationToken cancellationToken = default)
    {
        LastRoleId = roleId;
        LastQuery = query;
        return Task.FromResult(QueryResult);
    }

    public Task<ServiceResult> AssignAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
    {
        LastUserId = userId;
        LastRoleId = roleId;
        return Task.FromResult(AssignResult);
    }

    public Task<ServiceResult> RemoveAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
    {
        LastUserId = userId;
        LastRoleId = roleId;
        return Task.FromResult(RemoveResult);
    }
}