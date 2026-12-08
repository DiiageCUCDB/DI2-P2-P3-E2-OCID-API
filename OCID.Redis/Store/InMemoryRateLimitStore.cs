using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using OCID.Domain.Redis;
using OCID.Redis.Configuration;
using OCID.Redis.Interfaces;

namespace OCID.Redis.Store;

public sealed class InMemoryRateLimitStore : IRateLimitStore
{
    private const int MaximumTrackedClients = 10_000;
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, Bucket> _buckets = new();
    private readonly int _tokenLimit;
    private readonly double _tokensPerSecond;
    private readonly TimeSpan _fullRefillTime;
    private long _lastCleanupTicks;

    public InMemoryRateLimitStore(IOptions<RateLimitingOptions> options)
    {
        var value = options.Value;
        _tokenLimit = value.TokenLimit;
        _tokensPerSecond = (double)value.TokensPerPeriod / value.ReplenishmentPeriodSeconds;
        _fullRefillTime = TimeSpan.FromSeconds(value.TokenLimit / _tokensPerSecond);
    }

    public Task<RateLimitDecision> TryConsumeAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var now = DateTimeOffset.UtcNow;
        var bucket = _buckets.GetOrAdd(key, _ => new Bucket(_tokenLimit, now));
        RateLimitDecision decision;

        lock (bucket)
        {
            var elapsedSeconds = Math.Max(0, (now - bucket.LastUpdated).TotalSeconds);
            bucket.Tokens = Math.Min(_tokenLimit, bucket.Tokens + elapsedSeconds * _tokensPerSecond);
            bucket.LastUpdated = now;

            if (bucket.Tokens >= 1)
            {
                bucket.Tokens--;
                decision = new RateLimitDecision(true, bucket.Tokens, TimeSpan.Zero);
            }
            else
            {
                decision = new RateLimitDecision(false, bucket.Tokens,
                    TimeSpan.FromSeconds((1 - bucket.Tokens) / _tokensPerSecond));
            }
        }

        RemoveExpiredBuckets(now);
        return Task.FromResult(decision);
    }

    private void RemoveExpiredBuckets(DateTimeOffset now)
    {
        if (_buckets.Count <= MaximumTrackedClients)
        {
            return;
        }

        var nowTicks = now.UtcDateTime.Ticks;
        var lastCleanupTicks = Interlocked.Read(ref _lastCleanupTicks);
        if (nowTicks - lastCleanupTicks < CleanupInterval.Ticks ||
            Interlocked.CompareExchange(ref _lastCleanupTicks, nowTicks, lastCleanupTicks) != lastCleanupTicks)
        {
            return;
        }

        foreach (var (key, bucket) in _buckets)
        {
            lock (bucket)
            {
                if (now - bucket.LastUpdated >= _fullRefillTime && bucket.Tokens >= _tokenLimit)
                {
                    _buckets.TryRemove(key, out _);
                }
            }
        }
    }

    private sealed class Bucket(double tokens, DateTimeOffset lastUpdated)
    {
        public double Tokens { get; set; } = tokens;

        public DateTimeOffset LastUpdated { get; set; } = lastUpdated;
    }
}