using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Repositories;

/// <summary>
/// Implémentation du repository de l'authentification.
/// </summary>
public class AuthRepository : IAuthRepository
{
    private readonly AppDbContext _db;

    public AuthRepository(AppDbContext db) => _db = db;

    public Task<User?> FindUserByEmailAsync(string email) =>
        _db.Users.FirstOrDefaultAsync(u => u.Email == email);

    public Task<Application?> FindApplicationByClientIdAsync(string clientId) =>
        _db.Applications.FirstOrDefaultAsync(a => a.ClientId == clientId);

    public Task<UserApplicationMfa?> GetMfaAsync(Guid userId, Guid appId) =>
        _db.UserApplicationMfas.FirstOrDefaultAsync(m => m.UserId == userId && m.ApplicationId == appId);

    public async Task AddMfaAsync(UserApplicationMfa mfa)
    {
        _db.UserApplicationMfas.Add(mfa);
        await _db.SaveChangesAsync();
    }

    public Task<string> GetUserEmailAsync(Guid userId) =>
        _db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstAsync();

    public Task<string> GetApplicationNameAsync(Guid appId) =>
        _db.Applications.Where(a => a.Id == appId).Select(a => a.Name).FirstAsync();

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}