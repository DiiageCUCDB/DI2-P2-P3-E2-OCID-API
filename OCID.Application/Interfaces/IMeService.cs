using OCID.Application.Common;
using OCID.Domain.Dto;

namespace OCID.Application.Interfaces;

public interface IMeService
{
    /// <summary>Returns me</summary>
    Task<ServiceResult<MeDto>> GetMeAsync(CancellationToken cancellationToken = default);
}