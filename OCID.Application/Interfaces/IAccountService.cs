using OCID.Application.Common;
using OCID.Domain.Dto.Account;

namespace OCID.Application.Interfaces;

public interface IAccountService
{
    /// <summary>Returns me</summary>
    Task<ServiceResult<MeDto>> GetMeAsync(CancellationToken cancellationToken = default);
}