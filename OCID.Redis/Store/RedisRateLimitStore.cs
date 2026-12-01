using System.Globalization;
using Microsoft.Extensions.Options;
using OCID.Domain.Redis;
using OCID.Redis.Configuration;
using OCID.Redis.Interfaces;
using StackExchange.Redis;

namespace OCID.Redis.Store;

public sealed class RedisRateLimitStore : IRateLimitStore
{
    private const string ConsumeScript = """
        local state = redis.call('HMGET', KEYS[1], 'tokens', 'updated')
        local nowParts = redis.call('TIME')
        local now = tonumber(nowParts[1]) * 1000 + math.floor(tonumber(nowParts[2]) / 1000)
        local capacity = tonumber(ARGV[1])
        local refillRate = tonumber(ARGV[2])
        local tokens = tonumber(state[1])
        local updated = tonumber(state[2])

        if tokens == nil then
            tokens = capacity
            updated = now
        end

        tokens = math.min(capacity, tokens + math.max(0, now - updated) * refillRate / 1000)
        local allowed = 0
        local retryMilliseconds = 0
        if tokens >= 1 then
            tokens = tokens - 1
            allowed = 1
        else
            retryMilliseconds = math.ceil((1 - tokens) / refillRate * 1000)
        end

        redis.call('HSET', KEYS[1], 'tokens', tokens, 'updated', now)
        redis.call('PEXPIRE', KEYS[1], ARGV[3])
        return {allowed, math.floor(tokens), retryMilliseconds}
        """;

    private readonly IDatabase _database;
    private readonly RateLimitingOptions _rateLimitOptions;
    private readonly string _keyPrefix;
    private readonly double _tokensPerSecond;
    private readonly long _keyExpiryMilliseconds;

    public RedisRateLimitStore(
        IConnectionMultiplexer connection,
        IOptions<RedisOptions> redisOptions,
        IOptions<RateLimitingOptions> rateLimitOptions)
    {
        _database = connection.GetDatabase(redisOptions.Value.Database);
        _keyPrefix = $"{redisOptions.Value.KeyPrefix}rate-limit:";
        _rateLimitOptions = rateLimitOptions.Value;
        _tokensPerSecond = (double)_rateLimitOptions.TokensPerPeriod /
                           _rateLimitOptions.ReplenishmentPeriodSeconds;
        _keyExpiryMilliseconds = Math.Max(1000,
            (long)Math.Min(long.MaxValue, Math.Ceiling(_rateLimitOptions.TokenLimit / _tokensPerSecond * 2000)));
    }

    public async Task<RateLimitDecision> TryConsumeAsync(string key, CancellationToken cancellationToken = default)
    {
        var result = (RedisResult[]?)await _database.ScriptEvaluateAsync(
                ConsumeScript,
                new RedisKey[] { _keyPrefix + key },
                new RedisValue[]
                {
                    _rateLimitOptions.TokenLimit,
                    _tokensPerSecond.ToString(CultureInfo.InvariantCulture),
                    _keyExpiryMilliseconds,
                })
            .WaitAsync(cancellationToken);

        if (result is not { Length: 3 })
        {
            throw new InvalidOperationException("Redis returned an invalid token-bucket result.");
        }

        var allowed = (long)result[0] == 1;
        var remainingTokens = (long)result[1];
        var retryAfter = TimeSpan.FromMilliseconds((long)result[2]);
        return new RateLimitDecision(allowed, remainingTokens, retryAfter);
    }
}