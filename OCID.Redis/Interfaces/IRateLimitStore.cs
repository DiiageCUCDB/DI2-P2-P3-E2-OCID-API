using OCID.Domain.Redis;

namespace OCID.Redis.Interfaces;

public interface IRateLimitStore
{
    Task<RateLimitDecision> TryConsumeAsync(string key, CancellationToken cancellationToken = default);
}