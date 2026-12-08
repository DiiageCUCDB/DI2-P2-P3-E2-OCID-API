using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using OCID.Redis.Configuration;
using OCID.Redis.Interfaces;

namespace OCID.Api.Middleware;

public sealed class RateLimitingMiddleware(
    RequestDelegate next,
    IRateLimitStore store,
    IOptions<RateLimitingOptions> options)
{
    private readonly RateLimitingOptions _options = options.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_options.Enabled || context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var clientAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(clientAddress)));
        var decision = await store.TryConsumeAsync(key, context.RequestAborted);

        context.Response.Headers["RateLimit-Limit"] = _options.TokenLimit.ToString(CultureInfo.InvariantCulture);
        context.Response.Headers["RateLimit-Remaining"] =
            Math.Floor(decision.RemainingTokens).ToString(CultureInfo.InvariantCulture);

        if (decision.Allowed)
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(decision.RetryAfter.TotalSeconds))
            .ToString(CultureInfo.InvariantCulture);
    }
}