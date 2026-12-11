using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OCID.Api.Extensions;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.ExternalIdentity;
//using OCID.Domain.Dto.Auth;

namespace OCID.Api.Controllers;

/// <summary>
/// Read-only endpoints for audit auth.
/// </summary>
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class AuthController : BaseController
{
    private readonly IAuthService _auth;
    private readonly IExternalIdentityService _identity;
    private readonly IConfiguration _configuration;
    private string MfaToken => Request.Headers.Authorization.ToString().Replace("Bearer ", "");

    public AuthController(
        IAuthService auth,
        IExternalIdentityService identity,
        IConfiguration configuration,
        ILogService logs) : base(logs)
    {
        _auth = auth;
        _identity = identity;
        _configuration = configuration;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest r)
    {
        var res = await _auth.LoginAsync(r);
        return res is null ? Unauthorized() : Ok(res);
    }
    ///
    /// Login
    ///


    /// Register
    ///


    ///
    /// me
    ///


    ///
    /// refresh
    ///


    ///
    /// 2mfa
    ///
    
    /// <summary>
    /// Première connexion : renvoie l'URI du QR code. Exige le mfaToken en Bearer.
    /// </summary>
    /// <returns>L'URI du QR Code généré</returns>
    [HttpPost("2mfa/setup")]
    public async Task<IActionResult> Setup()
    {
        var uri = await _auth.SetupAsync(MfaToken);
        return uri is null ? Unauthorized() : Ok(new { otpauthUri = uri });
    }

    /// <summary>
    /// Première connexion : valide le premier code et active le MFA.
    /// </summary>
    [HttpPost("2mfa/confirm")]
    public async Task<IActionResult> Confirm(CodeRequest r)
    {
        var user = await _auth.ConfirmAsync(MfaToken, r.Code);
        if (user is null) return Unauthorized();
        await SignInSessionAsync(user);
        return Ok();
    }

    /// <summary>
    /// Connexions suivantes : valide le code TOTP.
    /// </summary>
    [HttpPost("2mfa/verify")]
    public async Task<IActionResult> Verify(CodeRequest r)
    {
        var user = await _auth.VerifyAsync(MfaToken, r.Code);
        if (user is null) return Unauthorized();
        await SignInSessionAsync(user);
        return Ok();
    }
    
    private Task SignInSessionAsync(MfaUser user)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
        ],
            ExternalAuthenticationExtensions.ApplicationCookieScheme);
        return HttpContext.SignInAsync(
            ExternalAuthenticationExtensions.ApplicationCookieScheme, new ClaimsPrincipal(identity));
    }

    ///
    /// connecteur
    ///

    /// <summary>
    /// Where the browser lands once a provider has authenticated the user: opens the OCID session
    /// (flow "login") or attaches the provider to the signed-in account (flow "link").
    /// </summary>
    [AllowAnonymous]
    [HttpGet("callback")]
    public async Task<IActionResult> ExternalCallback(CancellationToken cancellationToken)
    {
        var frontend = ExternalAuthenticationExtensions.FrontendUrl(_configuration);
        var external = await HttpContext.AuthenticateAsync(ExternalAuthenticationExtensions.ExternalCookieScheme);
        // The temporary cookie is single use.
        await HttpContext.SignOutAsync(ExternalAuthenticationExtensions.ExternalCookieScheme);

        if (!external.Succeeded
            || !external.Properties.Items.TryGetValue("ocid:provider", out var provider)
            || !external.Properties.Items.TryGetValue("ocid:flow", out var flow)
            || provider is null)
            return Redirect($"{frontend}/signin?error=external_failed");

        var profile = CreateProfile(provider, external.Principal, external.Properties);

        if (flow == "link")
        {
            // The session must still belong to the user who started the link.
            external.Properties.Items.TryGetValue("ocid:user", out var expectedUser);
            if (CurrentUserId is not { } currentUser || currentUser.ToString() != expectedUser)
                return Redirect($"{frontend}/account/security?external=link-failed");

            var outcome = await _identity.LinkExternalAsync(currentUser, profile, cancellationToken);
            if (outcome != ExternalAuthOutcome.Succeeded)
                return Redirect($"{frontend}/account/security?external=link-failed");

            await LogAsync("external.linked", currentUser, ct: cancellationToken);
            return Redirect($"{frontend}/account/security?external=linked-{provider}");
        }

        var result = await _identity.SignInOrCreateExternalAsync(profile, cancellationToken);
        if (result.Outcome != ExternalAuthOutcome.Succeeded || result.UserId is not { } userId)
        {
            var error = result.Outcome == ExternalAuthOutcome.ExistingAccount
                ? "existing_account"
                : "external_failed";
            return Redirect($"{frontend}/signin?error={error}");
        }

        var mfa = await _auth.StartMfaAsync(userId, _configuration["Auth:ConsoleClientId"]!);
        if (mfa is null)
            return Redirect($"{frontend}/signin?error=external_failed");

        await LogAsync("external.signed_in", userId, ct: cancellationToken);

        var page = mfa.FirstConnexion ? "setup-2fa" : "2fa";
        var email = Uri.EscapeDataString(result.Email ?? string.Empty);
        return Redirect($"{frontend}/{page}#mfa={Uri.EscapeDataString(mfa.MfaToken)}&email={email}");
    }
}