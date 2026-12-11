using OCID.Domain.Dto.Passkeys;
using OCID.Infrastructure.Interfaces;
using OCID.Redis.Interfaces;

namespace OCID.Infrastructure.Repositories;

/// <summary>Challenges WebAuthn gardés dans Redis, qui gère l'expiration et la lecture-suppression atomique.</summary>
public class PasskeyChallengeRepository : IPasskeyChallengeRepository
{
    private readonly IRedisClient _redis;

    public PasskeyChallengeRepository(IRedisClient redis) => _redis = redis;

    public Task SaveAsync(
        string key,
        PasskeyChallenge challenge,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default) =>
        _redis.SetAsync(key, challenge, lifetime, cancellationToken);

    public Task<PasskeyChallenge?> TakeAsync(string key, CancellationToken cancellationToken = default) =>
        _redis.GetAndDeleteAsync<PasskeyChallenge>(key, cancellationToken);
}
