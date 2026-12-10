using OCID.Infrastructure.Data;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class AuthRepository : IAuthRepository
{
    private readonly AppDbContext _db;

    public AuthRepository(AppDbContext db) => _db = db;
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