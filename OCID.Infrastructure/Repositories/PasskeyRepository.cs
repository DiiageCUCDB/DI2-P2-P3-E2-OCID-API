using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class PasskeyRepository : IPasskeyRepository
{
    private readonly AppDbContext _db;

    public PasskeyRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<UserPasskey>> ListByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var passkeys = await _db.UserPasskeys.AsNoTracking()
            .Where(passkey => passkey.UserId == userId)
            .ToListAsync(cancellationToken);

        // Tri en mémoire : un utilisateur n'a que quelques passkeys, et SQLite (tests) ne trie pas les DateTimeOffset.
        return passkeys.OrderByDescending(passkey => passkey.CreatedAt).ToList();
    }

    public Task<UserPasskey?> GetByCredentialIdAsync(
        byte[] credentialId,
        CancellationToken cancellationToken = default) =>
        _db.UserPasskeys.AsNoTracking()
            .Include(passkey => passkey.User)
            .SingleOrDefaultAsync(passkey => passkey.CredentialId == credentialId, cancellationToken);

    public Task<bool> CredentialIdExistsAsync(byte[] credentialId, CancellationToken cancellationToken = default) =>
        _db.UserPasskeys.AnyAsync(passkey => passkey.CredentialId == credentialId, cancellationToken);

    public async Task<bool> AddAsync(UserPasskey passkey, CancellationToken cancellationToken = default)
    {
        _db.UserPasskeys.Add(passkey);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // Deux enregistrements simultanés de la même clé : l'index unique a refusé le second.
            if (await CredentialIdExistsAfterFailureAsync(passkey, cancellationToken)) return false;
            throw;
        }
    }

    public async Task RecordUseAsync(
        Guid passkeyId,
        long signCount,
        bool isBackedUp,
        DateTimeOffset usedAt,
        CancellationToken cancellationToken = default)
    {
        var passkey = await _db.UserPasskeys.SingleOrDefaultAsync(p => p.Id == passkeyId, cancellationToken);
        if (passkey is null) return;

        passkey.SignCount = signCount;
        passkey.IsBackedUp = isBackedUp;
        passkey.LastUsedAt = usedAt;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid passkeyId, CancellationToken cancellationToken = default)
    {
        var passkey = await _db.UserPasskeys
            .SingleOrDefaultAsync(p => p.Id == passkeyId && p.UserId == userId, cancellationToken);
        if (passkey is null) return false;

        _db.UserPasskeys.Remove(passkey);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> CredentialIdExistsAfterFailureAsync(UserPasskey passkey, CancellationToken cancellationToken)
    {
        // L'entité refusée reste suivie : on la détache pour que le contexte reste utilisable.
        _db.Entry(passkey).State = EntityState.Detached;
        return await _db.UserPasskeys.AsNoTracking()
            .AnyAsync(p => p.CredentialId == passkey.CredentialId, cancellationToken);
    }
}
