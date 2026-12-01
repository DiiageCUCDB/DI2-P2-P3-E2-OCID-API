using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OCID.Redis.Configuration;
using OCID.Redis.Interfaces;
using OCID.Redis.Store;

namespace OCID.Redis.Extensions;

public static class RateLimitingServiceCollectionExtensions
{
    public static IServiceCollection AddRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.SectionName))
            .Validate(options => options.Store is not null &&
                                 (options.Store.Equals("Memory", StringComparison.OrdinalIgnoreCase) ||
                                  options.Store.Equals("Redis", StringComparison.OrdinalIgnoreCase)),
                "RateLimiting:Store must be either Memory or Redis.")
            .Validate(options => options.TokenLimit > 0, "RateLimiting:TokenLimit must be greater than zero.")
            .Validate(options => options.TokensPerPeriod > 0,
                "RateLimiting:TokensPerPeriod must be greater than zero.")
            .Validate(options => options.ReplenishmentPeriodSeconds > 0,
                "RateLimiting:ReplenishmentPeriodSeconds must be greater than zero.")
            .ValidateOnStart();

        var store = configuration[$"{RateLimitingOptions.SectionName}:Store"] ?? "Memory";
        if (store.Equals("Memory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IRateLimitStore, InMemoryRateLimitStore>();
        }
        else if (store.Equals("Redis", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IRateLimitStore, RedisRateLimitStore>();
        }
        else
        {
            throw new InvalidOperationException("RateLimiting:Store must be either Memory or Redis.");
        }

        return services;
    }
}