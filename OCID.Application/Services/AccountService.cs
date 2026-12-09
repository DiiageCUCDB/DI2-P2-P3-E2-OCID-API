using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.Account;

namespace OCID.Application.Services;

public class AccountService : IAccountService
{
    private readonly IAuthService _auth;

    public AccountService(IAuthService auth) {
        _auth = auth;
    }

    public async Task<ServiceResult<MeDto>> GetMeAsync(CancellationToken cancellationToken = default)
    {
        return null;
    }
}