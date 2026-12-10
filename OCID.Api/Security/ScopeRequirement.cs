using Microsoft.AspNetCore.Authorization;

namespace OCID.Api.Security;

public sealed record ScopeRequirement(string Scope) : IAuthorizationRequirement;