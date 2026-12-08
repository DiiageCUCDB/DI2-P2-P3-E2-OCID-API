using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using OCID.Api.Middleware;
using OCID.Domain.Redis;
using OCID.Redis.Configuration;
using OCID.Redis.Interfaces;

namespace OCID.Api.Tests;

public class RateLimitingTests
{
    [Fact]
    public async Task Middleware_ReturnsTooManyRequestsWhenBucketIsEmpty()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Loopback;
        var middleware = new RateLimitingMiddleware(
            _ => Task.CompletedTask,
            new DenyingRateLimitStore(),
            Options.Create(new RateLimitingOptions()));

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status429TooManyRequests, context.Response.StatusCode);
        Assert.Equal("1", context.Response.Headers.RetryAfter);
    }

    private sealed class DenyingRateLimitStore : IRateLimitStore
    {
        public Task<RateLimitDecision> TryConsumeAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RateLimitDecision(false, 0, TimeSpan.FromMilliseconds(100)));
    }
}