using OCID.Domain.Dto.ExternalIdentity;

namespace OCID.Application.Interfaces;

public interface IExternalIdentityService
{
    Task<ExternalAuthResult> SignInOrCreateExternalAsync(
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default);

    Task<ExternalAuthOutcome> LinkExternalAsync(
        Guid userId,
        ExternalProviderProfile profile,
        CancellationToken cancellationToken = default);

    Task<ExternalConnectionDto[]> GetExternalConnectionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ExternalAuthOutcome> UnlinkExternalAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default);

    Task<string?> GetExternalAccessTokenAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default);
}