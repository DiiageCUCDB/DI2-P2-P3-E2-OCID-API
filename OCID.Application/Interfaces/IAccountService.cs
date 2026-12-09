using OCID.Application.Common;
using OCID.Domain.Dto.Account;

namespace OCID.Application.Interfaces;

public interface IAccountService
{
    /// <summary>Returns the current user's information and application scopes.</summary>
    Task<ServiceResult<MeDto>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Returns the authentication methods configured for the current user.</summary>
    Task<ServiceResult<MeSecurityDto>> GetSecurityAsync(Guid userId, CancellationToken cancellationToken = default);
}