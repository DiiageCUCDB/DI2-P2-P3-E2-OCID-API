using OCID.Application.Common;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Role;

namespace OCID.Application.Interfaces;

public interface IRoleService
{
    /// <summary>Retourne une page de rôles filtrée par <see cref="PageQuery.Q"/> (nom ou description).</summary>
    Task<Paged<RoleDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default);

    /// <summary>Retourne un rôle, ou <see cref="ResultStatus.NotFound"/>.</summary>
    Task<ServiceResult<RoleDto>> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crée un rôle. <see cref="ResultStatus.Conflict"/> si le nom existe déjà,
    /// <see cref="ResultStatus.Invalid"/> si le nom est vide ou si un scope est inconnu.
    /// </summary>
    Task<ServiceResult<RoleDto>> CreateAsync(SaveRoleRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remplace un rôle. <see cref="ResultStatus.NotFound"/> s'il n'existe pas,
    /// <see cref="ResultStatus.Conflict"/> si le nom appartient à un autre rôle,
    /// <see cref="ResultStatus.Invalid"/> si le nom est vide ou si un scope est inconnu.
    /// </summary>
    Task<ServiceResult<RoleDto>> UpdateAsync(
        Guid id, SaveRoleRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime un rôle. <see cref="ResultStatus.NotFound"/> s'il n'existe pas,
    /// <see cref="ResultStatus.Conflict"/> s'il est encore attribué à des utilisateurs.
    /// </summary>
    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
