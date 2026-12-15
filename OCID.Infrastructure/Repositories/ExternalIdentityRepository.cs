using System.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using OCID.Domain.Dto.ExternalIdentity;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class ExternalIdentityRepository : IExternalIdentityRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly IDataProtector _protector;

    public ExternalIdentityRepository(IDbContextFactory<AppDbContext> factory, IDataProtectionProvider protectionProvider)
    {
        _factory = factory;
        _protector = protectionProvider.CreateProtector("OCID.ExternalIdentityTokens.v1");
    }

    public async Task<ExternalIdentityAccount?> GetExternalIdentityAsync(
        string provider,
        string subject,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        return await db.ExternalIdentities.AsNoTracking()
            .Where(identity => identity.Provider == provider && identity.Subject == subject)
            .Select(identity => new ExternalIdentityAccount(identity.UserId, identity.User.Email))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExternalEmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        var normalizedEmail = email.ToLower();
        return await db.Users.AnyAsync(user => user.Email.ToLower() == normalizedEmail, cancellationToken);
    }

    public async Task<ExternalIdentityAccount?> CreateExternalUserAsync(
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(profile.Email)) return null;

        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        var user = new User
        {
            Email = profile.Email,
            PasswordHash = string.Empty,
        };
        db.Users.Add(user);
        db.ExternalIdentities.Add(CreateIdentity(user.Id, profile));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new ExternalIdentityAccount(user.Id, user.Email);
        }
        catch (DbUpdateException)
        {
            return null;
        }
    }

    public async Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        return await db.Users.AnyAsync(user => user.Id == userId, cancellationToken);
    }

    public async Task<bool> ProviderIsLinkedAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        return await db.ExternalIdentities.AnyAsync(
            identity => identity.UserId == userId && identity.Provider == provider,
            cancellationToken);
    }

    public async Task<bool> AddExternalIdentityAsync(
        Guid userId,
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        db.ExternalIdentities.Add(CreateIdentity(userId, profile));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    public async Task<bool> UpdateExternalIdentityAsync(
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        var identity = await db.ExternalIdentities.SingleOrDefaultAsync(
            item => item.Provider == profile.Provider && item.Subject == profile.Subject,
            cancellationToken);
        if (identity is null) return false;

        UpdateIdentity(identity, profile);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ExternalAuthOutcome> UnlinkExternalIdentityAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var identity = await db.ExternalIdentities
            .Include(item => item.User)
            .SingleOrDefaultAsync(
                item => item.UserId == userId && item.Provider == provider,
                cancellationToken);
        if (identity is null) return ExternalAuthOutcome.NotFound;

        var count = await db.ExternalIdentities.CountAsync(item => item.UserId == userId, cancellationToken);
        if (string.IsNullOrWhiteSpace(identity.User.PasswordHash) && count <= 1)
            return ExternalAuthOutcome.LastSignInMethod;

        db.ExternalIdentities.Remove(identity);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ExternalAuthOutcome.Succeeded;
    }

    public async Task<ExternalConnectionDto[]> GetExternalConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        return await db.ExternalIdentities.AsNoTracking()
            .Where(identity => identity.UserId == userId)
            .OrderBy(identity => identity.Provider)
            .Select(identity => new ExternalConnectionDto(
                identity.Provider,
                identity.Email,
                identity.DisplayName,
                identity.CreatedAt,
                identity.AccessTokenExpiresAt))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<string?> GetExternalAccessTokenAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);
        var identity = await db.ExternalIdentities.AsNoTracking().SingleOrDefaultAsync(
            item => item.UserId == userId && item.Provider == provider,
            cancellationToken);
        if (identity?.ProtectedAccessToken is null) return null;

        return Protectors(identity.Provider, identity.Subject).Unprotect(identity.ProtectedAccessToken);
    }

    private ExternalIdentity CreateIdentity(Guid userId, ExternalProviderProfile profile)
    {
        var identity = new ExternalIdentity
        {
            UserId = userId,
            Provider = profile.Provider,
            Subject = profile.Subject,
            Email = profile.Email,
            DisplayName = profile.DisplayName,
            AccessTokenExpiresAt = profile.AccessTokenExpiresAt,
            GrantedScopes = profile.GrantedScopes,
        };
        UpdateIdentity(identity, profile);
        return identity;
    }

    private void UpdateIdentity(ExternalIdentity identity, ExternalProviderProfile profile)
    {
        identity.Email = profile.Email ?? identity.Email;
        identity.DisplayName = profile.DisplayName ?? identity.DisplayName;
        identity.ProtectedAccessToken = Protect(profile.AccessToken, profile.Provider, profile.Subject)
                                        ?? identity.ProtectedAccessToken;
        identity.ProtectedRefreshToken = Protect(profile.RefreshToken, profile.Provider, profile.Subject)
                                         ?? identity.ProtectedRefreshToken;
        identity.AccessTokenExpiresAt = profile.AccessTokenExpiresAt ?? identity.AccessTokenExpiresAt;
        identity.GrantedScopes = profile.GrantedScopes ?? identity.GrantedScopes;
        identity.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private string? Protect(string? token, string provider, string subject) =>
        string.IsNullOrWhiteSpace(token) ? null : Protectors(provider, subject).Protect(token);

    private IDataProtector Protectors(string provider, string subject) =>
        _protector.CreateProtector(provider).CreateProtector(subject);
}