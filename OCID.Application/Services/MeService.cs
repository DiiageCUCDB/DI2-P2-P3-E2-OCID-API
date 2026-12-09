using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Application.Services;

public class MeService : IMeService
{
    private readonly IAuthService _auth;

    public MeService(IAuthService auth) {
        _auth = auth;
    }

    public async Task<ServiceResult<MeDto>> GetMeAsync(CancellationToken cancellationToken = default)
    {
        return null;
    }
}