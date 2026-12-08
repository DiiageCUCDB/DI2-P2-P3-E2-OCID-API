using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Api.Extensions;
using OCID.Domain.Dto.Auth;

namespace OCID.Api.Controllers;

[Route("api/external")]
[Produces("application/json")]
public sealed class ExternalIdentityController : BaseController
{
    private readonly IExternalIdentityService _identity;
    private readonly IConfiguration _configuration;

    public ExternalIdentityController(
        IExternalIdentityService identity,
        IConfiguration configuration,
        ILogService logService) : base(logService)
    {
        _identity = identity;
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpGet("providers")]
    public IActionResult GetProviders() => Ok(Providers.Select(provider => new
    {
        provider.Id,
        provider.Name,
        Enabled = ExternalAuthenticationExtensions.IsProviderConfigured(_configuration, provider.Id),
    }));

    [AllowAnonymous]
    [HttpGet("{provider}/login")]
    public IActionResult Login(string provider) => StartExternalFlow(provider, "login");

    [Authorize]
    [HttpGet("{provider}/link")]
    public IActionResult Link(string provider) => StartExternalFlow(provider, "link");

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => CurrentUserId is { } id
        ? Ok(new { Id = id, Email = User.FindFirstValue(ClaimTypes.Email) })
        : Unauthorized();

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(ExternalAuthenticationExtensions.ApplicationCookieScheme);
        return NoContent();
    }

    [Authorize]
    [HttpGet("connections")]
    public async Task<IActionResult> GetConnections(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null) return Unauthorized();
        return Ok(await _identity.GetExternalConnectionsAsync(userId.Value, cancellationToken));
    }

    [Authorize]
    [HttpDelete("connections/{provider}")]
    public async Task<IActionResult> Unlink(string provider, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null) return Unauthorized();

        var outcome = await _identity.UnlinkExternalAsync(
            userId.Value, provider.ToLowerInvariant(), cancellationToken);
        return outcome switch
        {
            ExternalAuthOutcome.Succeeded => NoContent(),
            ExternalAuthOutcome.LastSignInMethod => Conflict(new ProblemDetails
            {
                Title = "Cannot disconnect the only sign-in method.",
                Status = StatusCodes.Status409Conflict,
            }),
            _ => NotFound(),
        };
    }

    private IActionResult StartExternalFlow(string provider, string flow)
    {
        provider = provider.ToLowerInvariant();
        if (!Providers.Any(candidate => candidate.Id == provider)) return NotFound();
        if (!ExternalAuthenticationExtensions.IsProviderConfigured(_configuration, provider))
            return BadRequest(new ProblemDetails
            {
                Title = "This external provider is not configured.",
                Status = StatusCodes.Status400BadRequest,
            });

        var properties = new AuthenticationProperties
        {
            RedirectUri = "/api/auth/callback",
        };
        properties.Items["ocid:provider"] = provider;
        properties.Items["ocid:flow"] = flow;
        if (flow == "link")
        {
            var userId = CurrentUserId;
            if (userId is null) return Unauthorized();
            properties.Items["ocid:user"] = userId.Value.ToString();
        }

        return Challenge(properties, provider);
    }
}