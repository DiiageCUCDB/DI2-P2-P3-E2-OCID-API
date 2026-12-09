using OCID.Domain.Dto.ExternalIdentity;

namespace OCID.Infrastructure.Interfaces;

public interface IExternalIdentityRepository
{
    Task<ExternalIdentityAccount?> GetExternalIdentityAsync(
        string provider,
        string subject,
        CancellationToken cancellationToken = default);

    Task<bool> ExternalEmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<ExternalIdentityAccount?> CreateExternalUserAsync(
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default);

    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> ProviderIsLinkedAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default);

    Task<bool> AddExternalIdentityAsync(
        Guid userId,
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateExternalIdentityAsync(
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default);

    Task<ExternalAuthOutcome> UnlinkExternalIdentityAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default);

    Task<ExternalConnectionDto[]> GetExternalConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<string?> GetExternalAccessTokenAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default);
}