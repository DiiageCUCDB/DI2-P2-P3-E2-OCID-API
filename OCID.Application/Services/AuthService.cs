using OCID.Application.Interfaces;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

public class AuthService : IAuthService
{
    private readonly IAuthRepository _authRepository;

    public AuthService(IAuthRepository authRepository) => _authRepository = authRepository;
    ///
    /// Login
    ///


    /// Register
    ///


    ///
    /// me
    ///


    ///
    /// refresh
    ///


    ///
    /// 2mfa
    ///


    ///
    /// passkey
    ///

    ///
    /// connecteur
    ///
}