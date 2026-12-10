using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

public class ScopeService : IScopeService
{
    private readonly IScopeRepository _scopeRepository;

    public ScopeService(IScopeRepository scopeRepository) => _scopeRepository = scopeRepository;

    public async Task<List<ScopeResponse>> GetAllAsync(
        ScopeFilter? filter = null,
        CancellationToken cancellationToken = default)
    {
        var scopes = await _scopeRepository.GetAllAsync(filter?.Name, filter?.Description, cancellationToken);
        return scopes.Select(ToResponse).ToList();
    }

    public async Task<ScopeResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var scope = await _scopeRepository.GetByIdAsync(id, cancellationToken);
        return scope is null ? null : ToResponse(scope);
    }

    private static ScopeResponse ToResponse(Scope scope) => new()
    {
        Id = scope.Id,
        Name = scope.Name,
        Description = scope.Description
    };
}
