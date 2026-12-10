using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace OCID.Api.Security;

public sealed class ScopeAuthorizationPolicyProvider : IAuthorizationPolicyProvider
{
    private const string PolicyPrefix = "scope:";
    private readonly DefaultAuthorizationPolicyProvider _fallbackPolicyProvider;

    public ScopeAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        _fallbackPolicyProvider = new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(PolicyPrefix, StringComparison.Ordinal))
            return _fallbackPolicyProvider.GetPolicyAsync(policyName);

        var scope = policyName[PolicyPrefix.Length..];
        if (string.IsNullOrWhiteSpace(scope))
            return Task.FromResult<AuthorizationPolicy?>(null);

        var policy = new AuthorizationPolicyBuilder(JwtAuthenticationDefaults.Scheme)
            .RequireAuthenticatedUser()
            .AddRequirements(new ScopeRequirement(scope))
            .Build();
        return Task.FromResult<AuthorizationPolicy?>(policy);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
        => _fallbackPolicyProvider.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
        => _fallbackPolicyProvider.GetFallbackPolicyAsync();

    public static string GetPolicyName(string scope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        return $"{PolicyPrefix}{scope}";
    }
}