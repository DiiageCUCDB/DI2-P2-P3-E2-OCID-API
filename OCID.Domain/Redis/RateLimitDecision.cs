namespace OCID.Domain.Redis;

public sealed record RateLimitDecision(bool Allowed, double RemainingTokens, TimeSpan RetryAfter);