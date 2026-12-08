using Microsoft.Extensions.Options;
using OCID.Redis.Configuration;
using OCID.Redis.Store;

namespace OCID.Redis.Tests;

public class RateLimitingTests
{
    [Fact]
    public async Task InMemoryStore_DeniesRequestsAfterBucketIsEmpty()
    {
        var options = Options.Create(new RateLimitingOptions
        {
            TokenLimit = 2,
            TokensPerPeriod = 1,
            ReplenishmentPeriodSeconds = 60,
        });
        var store = new InMemoryRateLimitStore(options);

        Assert.True((await store.TryConsumeAsync("client")).Allowed);
        Assert.True((await store.TryConsumeAsync("client")).Allowed);
        var denied = await store.TryConsumeAsync("client");

        Assert.False(denied.Allowed);
        Assert.True(denied.RetryAfter > TimeSpan.Zero);
    }
}