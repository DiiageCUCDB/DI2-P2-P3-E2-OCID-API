using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Role;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;

    public RoleService(IRoleRepository roleRepository) => _roleRepository = roleRepository;

    public async Task<Paged<RoleDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default)
    {
        var search = string.IsNullOrWhiteSpace(query.Q) ? null : query.Q.Trim();

        var (roles, total) = await _roleRepository.QueryAsync(search, query.Skip, query.Take, cancellationToken);

        return new Paged<RoleDto>(roles.Select(ToDto).ToList(), total, query.Skip, query.Take);
    }

    public async Task<ServiceResult<RoleDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var role = await _roleRepository.GetByIdAsync(id, cancellationToken);
        return role is null
            ? ServiceResult<RoleDto>.NotFound($"Role '{id}' not found.")
            : ServiceResult<RoleDto>.Ok(ToDto(role));
    }

    public async Task<ServiceResult<RoleDto>> CreateAsync(
        SaveRoleRequest request, CancellationToken cancellationToken = default)
    {
        var (name, description, error) = Normalize(request);
        if (error is not null) return ServiceResult<RoleDto>.Invalid(error);

        if (await _roleRepository.NameExistsAsync(name, null, cancellationToken))
            return ServiceResult<RoleDto>.Conflict($"A role named '{name}' already exists.");

        var (scopeIds, scopeError) = await ResolveScopesAsync(request.Scopes, cancellationToken);
        if (scopeError is not null) return ServiceResult<RoleDto>.Invalid(scopeError);

        try
        {
            var created = await _roleRepository.AddAsync(
                new Role { Name = name, Description = description }, scopeIds, cancellationToken);

            return ServiceResult<RoleDto>.Created(ToDto(created));
        }
        catch (RoleNameConflictException)
        {
            return ServiceResult<RoleDto>.Conflict($"A role named '{name}' already exists.");
        }
    }

    public async Task<ServiceResult<RoleDto>> UpdateAsync(
        Guid id, SaveRoleRequest request, CancellationToken cancellationToken = default)
    {
        var (name, description, error) = Normalize(request);
        if (error is not null) return ServiceResult<RoleDto>.Invalid(error);

        if (await _roleRepository.GetByIdAsync(id, cancellationToken) is null)
            return ServiceResult<RoleDto>.NotFound($"Role '{id}' not found.");

        if (await _roleRepository.NameExistsAsync(name, id, cancellationToken))
            return ServiceResult<RoleDto>.Conflict($"A role named '{name}' already exists.");

        var (scopeIds, scopeError) = await ResolveScopesAsync(request.Scopes, cancellationToken);
        if (scopeError is not null) return ServiceResult<RoleDto>.Invalid(scopeError);

        Role? updated;
        try
        {
            updated = await _roleRepository.UpdateAsync(id, name, description, scopeIds, cancellationToken);
        }
        catch (RoleNameConflictException)
        {
            return ServiceResult<RoleDto>.Conflict($"A role named '{name}' already exists.");
        }

        // Supprimé entre-temps par une autre requête.
        return updated is null
            ? ServiceResult<RoleDto>.NotFound($"Role '{id}' not found.")
            : ServiceResult<RoleDto>.Ok(ToDto(updated));
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (await _roleRepository.GetByIdAsync(id, cancellationToken) is null)
            return ServiceResult.NotFound($"Role '{id}' not found.");

        // La suppression retirerait en cascade le rôle de tous ses utilisateurs : on la refuse.
        if (await _roleRepository.HasUsersAsync(id, cancellationToken))
            return ServiceResult.Conflict("Role is still assigned to users.");

        return await _roleRepository.DeleteAsync(id, cancellationToken)
            ? ServiceResult.Success()
            : ServiceResult.NotFound($"Role '{id}' not found.");
    }

    private static (string Name, string? Description, string? Error) Normalize(SaveRoleRequest request)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) return (name, null, "Role name is required.");
        if (name.Length > 100) return (name, null, "Role name too long (max 100).");

        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        if (description?.Length > 500) return (name, null, "Role description too long (max 500).");

        return (name, description, null);
    }

    private async Task<(IReadOnlyCollection<Guid> ScopeIds, string? Error)> ResolveScopesAsync(
        IReadOnlyList<string>? requested, CancellationToken ct)
    {
        var names = (requested ?? [])
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (names.Count == 0) return ([], null);

        var found = await _roleRepository.GetScopesByNamesAsync(names, ct);

        var unknown = names.Except(found.Select(s => s.Name), StringComparer.Ordinal).ToList();
        if (unknown.Count > 0)
            return ([], $"Unknown scope(s): {string.Join(", ", unknown)}.");

        return (found.Select(s => s.Id).ToList(), null);
    }

    private static RoleDto ToDto(Role role) => new(
        role.Id,
        role.Name,
        role.Description,
        role.RoleScopes.Select(rs => rs.Scope.Name).Order(StringComparer.Ordinal).ToList());
}
