using Microsoft.AspNetCore.Authorization;

namespace OCID.Api.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequireScopeAttribute : AuthorizeAttribute
{
    public RequireScopeAttribute(string scope)
    {
        Policy = ScopeAuthorizationPolicyProvider.GetPolicyName(scope);
    }
}