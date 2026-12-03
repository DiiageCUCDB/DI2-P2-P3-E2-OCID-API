using OCID.Application.Common;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Applications;

namespace OCID.Application.Interfaces;

public interface IApplicationService
{
    /// <summary>Retourne une page d'applications filtrée par <see cref="PageQuery.Q"/> (nom ou client id).</summary>
    Task<Paged<ApplicationDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default);

    /// <summary>Retourne une application, ou <see cref="ResultStatus.NotFound"/>.</summary>
    Task<ServiceResult<ApplicationDto>> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crée une application : génère le <c>ClientId</c> et, pour un client confidentiel, un secret renvoyé une seule fois.
    /// <see cref="ResultStatus.Invalid"/> si le nom est vide, si une URI est invalide ou si un scope est inconnu.
    /// </summary>
    Task<ServiceResult<ApplicationCredentialsDto>> CreateAsync(
        CreateApplicationRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remplace une application. <see cref="ResultStatus.NotFound"/> si elle n'existe pas,
    /// <see cref="ResultStatus.Invalid"/> si le nom est vide, si une URI est invalide ou si un scope est inconnu.
    /// </summary>
    Task<ServiceResult<ApplicationDto>> UpdateAsync(
        Guid id, UpdateApplicationRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Génère un nouveau secret (l'ancien cesse immédiatement de fonctionner).
    /// <see cref="ResultStatus.NotFound"/> si l'application n'existe pas,
    /// <see cref="ResultStatus.Conflict"/> si c'est un client public (sans secret).
    /// </summary>
    Task<ServiceResult<ApplicationCredentialsDto>> RegenerateSecretAsync(
        Guid id, CancellationToken cancellationToken = default);

    /// <summary>Supprime une application et ses jetons. <see cref="ResultStatus.NotFound"/> si elle n'existe pas.</summary>
    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
