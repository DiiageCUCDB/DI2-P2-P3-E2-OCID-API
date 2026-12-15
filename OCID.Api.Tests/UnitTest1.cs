using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OCID.Api.Extensions;
using OCID.Api.Security;
using OCID.Domain.Dto.Auth;

namespace OCID.Api.Tests;

public class JwtAuthenticationTests
{
    [Fact]
    public async Task CustomBearerAuthentication_ValidatesToken_AndAuthorizationChecksScopes()
    {
        using var provider = CreateServiceProvider();
        var tokenService = provider.GetRequiredService<JwtTokenService>();
        var token = tokenService.CreateToken(
            "user-123",
            new JwtCommonClaimsDto("Jane Doe", "jane@example.test", ["users:read", "users:write"]));
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Headers.Authorization = $"Bearer {token}";

        var authentication = await context.AuthenticateAsync(JwtAuthenticationDefaults.Scheme);

        Assert.True(authentication.Succeeded);
        Assert.Equal("user-123", authentication.Principal!.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("Jane Doe", authentication.Principal.Identity?.Name);

        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var readAccess = await authorization.AuthorizeAsync(
            authentication.Principal,
            null,
            ScopeAuthorizationPolicyProvider.GetPolicyName("users:read"));
        var adminAccess = await authorization.AuthorizeAsync(
            authentication.Principal,
            null,
            ScopeAuthorizationPolicyProvider.GetPolicyName("roles:write"));

        Assert.True(readAccess.Succeeded);
        Assert.False(adminAccess.Succeeded);
    }

    [Fact]
    public async Task CustomBearerAuthentication_RejectsTamperedSignature()
    {
        using var provider = CreateServiceProvider();
        var token = provider.GetRequiredService<JwtTokenService>().CreateToken(
            "user-123",
            new JwtCommonClaimsDto(Scopes: ["users:read"]));
        var parts = token.Split('.');
        parts[2] = (parts[2][0] == 'A' ? "B" : "A") + parts[2][1..];
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Headers.Authorization = $"Bearer {string.Join('.', parts)}";

        var authentication = await context.AuthenticateAsync(JwtAuthenticationDefaults.Scheme);

        Assert.False(authentication.Succeeded);
    }

    private static ServiceProvider CreateServiceProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "ocid-api",
                ["Jwt:Audience"] = "ocid-app",
                ["Jwt:Key"] = "a-test-signing-secret-that-is-at-least-32-bytes",
                ["Jwt:ExpirationMinutes"] = "10"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJwtAuthentication(configuration);
        return services.BuildServiceProvider();
    }
}
