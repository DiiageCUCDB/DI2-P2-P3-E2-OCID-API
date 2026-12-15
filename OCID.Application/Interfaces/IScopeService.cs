using OCID.Domain.Dto;

namespace OCID.Application.Interfaces;

public interface IScopeService
{
    Task<List<ScopeResponse>> GetAllAsync(ScopeFilter? filter = null, CancellationToken cancellationToken = default);

    Task<ScopeResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
