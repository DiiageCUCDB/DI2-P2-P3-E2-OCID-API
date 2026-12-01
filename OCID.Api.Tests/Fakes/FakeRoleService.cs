using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Role;

namespace OCID.Api.Tests.Fakes;

/// <summary>Service de rôles dont les réponses sont fixées par le test ; mémorise les arguments reçus.</summary>
internal sealed class FakeRoleService : IRoleService
{
    public static readonly RoleDto Sample = new(
        Guid.Parse("018f0000-0000-7000-8000-000000000001"), "admin", "Administration", ["openid"]);

    public Paged<RoleDto> QueryResult { get; set; } = new([Sample], 1, 0, PageQuery.DefaultTake);
    public ServiceResult<RoleDto> GetResult { get; set; } = ServiceResult<RoleDto>.Ok(Sample);
    public ServiceResult<RoleDto> CreateResult { get; set; } = ServiceResult<RoleDto>.Created(Sample);
    public ServiceResult<RoleDto> UpdateResult { get; set; } = ServiceResult<RoleDto>.Ok(Sample);
    public ServiceResult DeleteResult { get; set; } = ServiceResult.Success();

    public PageQuery? LastQuery { get; private set; }
    public Guid? LastId { get; private set; }
    public SaveRoleRequest? LastRequest { get; private set; }

    public Task<Paged<RoleDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default)
    {
        LastQuery = query;
        return Task.FromResult(QueryResult);
    }

    public Task<ServiceResult<RoleDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        LastId = id;
        return Task.FromResult(GetResult);
    }

    public Task<ServiceResult<RoleDto>> CreateAsync(SaveRoleRequest request, CancellationToken cancellationToken = default)
    {
        LastRequest = request;
        return Task.FromResult(CreateResult);
    }

    public Task<ServiceResult<RoleDto>> UpdateAsync(
        Guid id, SaveRoleRequest request, CancellationToken cancellationToken = default)
    {
        LastId = id;
        LastRequest = request;
        return Task.FromResult(UpdateResult);
    }

    public Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        LastId = id;
        return Task.FromResult(DeleteResult);
    }
}
