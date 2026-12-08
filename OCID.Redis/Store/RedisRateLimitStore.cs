using Microsoft.Extensions.Options;
using OCID.Domain.Redis;
using OCID.Redis.Configuration;
using OCID.Redis.Interfaces;

namespace OCID.Redis.Store;

public sealed class RedisRateLimitStore : IRateLimitStore
{
    private readonly IRedisClient _redisClient;
    private readonly RateLimitingOptions _rateLimitOptions;
    private readonly double _tokensPerSecond;
    private readonly long _keyExpiryMilliseconds;

    public RedisRateLimitStore(
        IRedisClient redisClient,
        IOptions<RateLimitingOptions> rateLimitOptions)
    {
        _redisClient = redisClient;
        _rateLimitOptions = rateLimitOptions.Value;
        _tokensPerSecond = (double)_rateLimitOptions.TokensPerPeriod /
                           _rateLimitOptions.ReplenishmentPeriodSeconds;
        _keyExpiryMilliseconds = Math.Max(1000,
            (long)Math.Min(long.MaxValue, Math.Ceiling(_rateLimitOptions.TokenLimit / _tokensPerSecond * 2000)));
    }

    public Task<RateLimitDecision> TryConsumeAsync(string key, CancellationToken cancellationToken = default) =>
        _redisClient.TryConsumeRateLimitTokenAsync(
            $"rate-limit:{key}",
            _rateLimitOptions.TokenLimit,
            _tokensPerSecond,
            _keyExpiryMilliseconds,
            cancellationToken);
}