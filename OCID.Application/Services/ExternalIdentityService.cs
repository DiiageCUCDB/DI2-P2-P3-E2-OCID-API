using OCID.Application.Interfaces;
using OCID.Domain.Dto.ExternalIdentity;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

public class ExternalIdentityService : IExternalIdentityService
{
    private static readonly HashSet<string> SupportedProviders = ["github", "microsoft", "google"];

    private readonly IExternalIdentityRepository _externalIdentityRepository;

    public ExternalIdentityService(IExternalIdentityRepository externalIdentityRepository) => _externalIdentityRepository = externalIdentityRepository;

    public async Task<ExternalAuthResult> SignInOrCreateExternalAsync(
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeProfile(profile, out profile))
            return new ExternalAuthResult(ExternalAuthOutcome.InvalidProfile);

        var existing = await _externalIdentityRepository.GetExternalIdentityAsync(
            profile.Provider, profile.Subject, cancellationToken);
        if (existing is not null)
        {
            await _externalIdentityRepository.UpdateExternalIdentityAsync(profile, cancellationToken);
            return new ExternalAuthResult(ExternalAuthOutcome.Succeeded, existing.UserId, existing.Email);
        }

        if (string.IsNullOrWhiteSpace(profile.Email))
            return new ExternalAuthResult(ExternalAuthOutcome.InvalidProfile);

        if (await _externalIdentityRepository.ExternalEmailExistsAsync(profile.Email, cancellationToken))
            return new ExternalAuthResult(ExternalAuthOutcome.ExistingAccount);

        var account = await _externalIdentityRepository.CreateExternalUserAsync(profile, cancellationToken);
        return account is null
            ? new ExternalAuthResult(ExternalAuthOutcome.ExistingAccount)
            : new ExternalAuthResult(ExternalAuthOutcome.Succeeded, account.UserId, account.Email);
    }

    public async Task<ExternalAuthOutcome> LinkExternalAsync(
        Guid userId,
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeProfile(profile, out profile)) return ExternalAuthOutcome.InvalidProfile;
        if (!await _externalIdentityRepository.UserExistsAsync(userId, cancellationToken))
            return ExternalAuthOutcome.NotFound;

        var existing = await _externalIdentityRepository.GetExternalIdentityAsync(
            profile.Provider, profile.Subject, cancellationToken);
        if (existing is not null)
        {
            if (existing.UserId != userId) return ExternalAuthOutcome.AlreadyLinked;
            await _externalIdentityRepository.UpdateExternalIdentityAsync(profile, cancellationToken);
            return ExternalAuthOutcome.Succeeded;
        }

        if (await _externalIdentityRepository.ProviderIsLinkedAsync(userId, profile.Provider, cancellationToken))
            return ExternalAuthOutcome.ProviderAlreadyLinked;

        return await _externalIdentityRepository.AddExternalIdentityAsync(userId, profile, cancellationToken)
            ? ExternalAuthOutcome.Succeeded
            : ExternalAuthOutcome.AlreadyLinked;
    }

    public Task<ExternalConnectionDto[]> GetExternalConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        _externalIdentityRepository.GetExternalConnectionsAsync(userId, cancellationToken);

    public Task<ExternalAuthOutcome> UnlinkExternalAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default)
    {
        provider = provider.Trim().ToLowerInvariant();
        return _externalIdentityRepository.UnlinkExternalIdentityAsync(userId, provider, cancellationToken);
    }

    public Task<string?> GetExternalAccessTokenAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default) =>
        _externalIdentityRepository.GetExternalAccessTokenAsync(userId, provider.Trim().ToLowerInvariant(), cancellationToken);

    private static bool TryNormalizeProfile(
        ExternalProviderProfile profile,
        out ExternalProviderProfile normalized)
    {
        if (profile is null)
        {
            normalized = new ExternalProviderProfile(string.Empty, string.Empty, null, null, null, null, null, null);
            return false;
        }
        normalized = profile with
        {
            Provider = profile.Provider?.Trim().ToLowerInvariant() ?? string.Empty,
            Subject = profile.Subject?.Trim() ?? string.Empty,
            Email = profile.Email?.Trim().ToLowerInvariant(),
        };

        return SupportedProviders.Contains(normalized.Provider)
               && !string.IsNullOrWhiteSpace(normalized.Subject);
    }
}