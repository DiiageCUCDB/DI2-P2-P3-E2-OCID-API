using Microsoft.AspNetCore.Authorization;

namespace OCID.Api.Security;

public sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeRequirement requirement)
    {
        var hasScope = context.User.FindAll("scope")
            .SelectMany(claim => claim.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Contains(requirement.Scope, StringComparer.Ordinal);

        if (hasScope)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}