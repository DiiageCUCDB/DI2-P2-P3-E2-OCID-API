using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OCID.Api.Extensions;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Auth;
using OCID.Domain.Dto.ExternalIdentity;
using OCID.Domain.Dto.Passkeys;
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
    private readonly IPasskeyService _passkeys;
    private readonly IConfiguration _configuration;
    private string MfaToken => Request.Headers.Authorization.ToString().Replace("Bearer ", "");

    public AuthController(
        IAuthService auth,
        IExternalIdentityService identity,
        IPasskeyService passkeys,
        IConfiguration configuration,
        ILogService logs) : base(logs)
    {
        _auth = auth;
        _identity = identity;
        _passkeys = passkeys;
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
    
    private Task SignInSessionAsync(MfaUser user) => SignInUserAsync(user.UserId, user.Email);

    /// <summary>Ferme la session OCID : supprime le cookie de session. Sans effet si personne n'est connecté.</summary>
    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        await HttpContext.SignOutAsync(ExternalAuthenticationExtensions.ApplicationCookieScheme);
        if (userId is not null) await LogAsync("auth.signed_out", userId, ct: cancellationToken);
        return NoContent();
    }

    /// <summary>Première connexion : démarre l'ajout d'une passkey comme 2e facteur. Exige le mfaToken en Bearer.</summary>
    [AllowAnonymous]
    [HttpPost("2mfa/passkey/register/options")]
    [ProducesResponseType<PasskeyOptionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PasskeyOptionsDto>> MfaPasskeyRegisterOptions(CancellationToken cancellationToken)
    {
        if (await _auth.FindMfaUserAsync(MfaToken, setupOnly: true) is not { } user) return Unauthorized();
        Response.Headers.CacheControl = "no-store";
        return ToActionResult(await _passkeys.BeginRegistrationAsync(user.UserId, cancellationToken));
    }

    /// <summary>Première connexion : enregistre la passkey, termine la configuration du MFA et ouvre la session.</summary>
    [AllowAnonymous]
    [HttpPost("2mfa/passkey/register/verify")]
    [ProducesResponseType<PasskeyDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PasskeyDto>> MfaPasskeyRegisterVerify(
        [FromBody] PasskeyRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        if (await _auth.FindMfaUserAsync(MfaToken, setupOnly: true) is not { } user) return Unauthorized();

        var result = await _passkeys.CompleteRegistrationAsync(user.UserId, request, cancellationToken);
        if (!result.IsSuccess) return ToProblem(result);

        if (await _auth.CompletePasskeySetupAsync(MfaToken) is null) return Unauthorized();
        await SignInSessionAsync(user);
        await LogAsync("passkey.registered", user.UserId, ct: cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    /// <summary>Connexions suivantes : démarre la vérification du 2e facteur par passkey. Exige le mfaToken en Bearer.</summary>
    [AllowAnonymous]
    [HttpPost("2mfa/passkey/login/options")]
    [ProducesResponseType<PasskeyOptionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PasskeyOptionsDto>> MfaPasskeyLoginOptions(CancellationToken cancellationToken)
    {
        if (await _auth.FindMfaUserAsync(MfaToken) is null) return Unauthorized();
        Response.Headers.CacheControl = "no-store";
        return ToActionResult(await _passkeys.BeginLoginAsync(cancellationToken));
    }

    /// <summary>
    /// Connexions suivantes : vérifie la passkey et ouvre la session. La passkey doit appartenir à l'utilisateur
    /// qui a saisi le mot de passe.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("2mfa/passkey/login/verify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MfaPasskeyLoginVerify(
        [FromBody] PasskeyLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (await _auth.FindMfaUserAsync(MfaToken) is not { } user) return Unauthorized();

        var result = await _passkeys.CompleteLoginAsync(request, cancellationToken);
        if (!result.IsSuccess || result.Value is null || result.Value.UserId != user.UserId)
        {
            await LogAsync("passkey.sign_in_failed", user.UserId, ct: cancellationToken);
            return Problem(detail: "This passkey can't be used for this account.", statusCode: StatusCodes.Status401Unauthorized);
        }

        await SignInSessionAsync(user);
        await LogAsync("passkey.signed_in", user.UserId, ct: cancellationToken);
        return Ok();
    }

    /// <summary>Démarre l'ajout d'une passkey au compte connecté : renvoie le challenge à faire signer.</summary>
    [Authorize]
    [HttpPost("passkey/register/options")]
    [ProducesResponseType<PasskeyOptionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PasskeyOptionsDto>> PasskeyRegisterOptions(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();
        Response.Headers.CacheControl = "no-store";
        return ToActionResult(await _passkeys.BeginRegistrationAsync(userId, cancellationToken));
    }

    /// <summary>Vérifie la réponse de l'appareil et enregistre la passkey.</summary>
    [Authorize]
    [HttpPost("passkey/register/verify")]
    [ProducesResponseType<PasskeyDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PasskeyDto>> PasskeyRegisterVerify(
        [FromBody] PasskeyRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();

        var result = await _passkeys.CompleteRegistrationAsync(userId, request, cancellationToken);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("passkey.registered", userId, ct: cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    /// <summary>Démarre une connexion par passkey : renvoie le challenge à faire signer.</summary>
    [AllowAnonymous]
    [HttpPost("passkey/login/options")]
    [ProducesResponseType<PasskeyOptionsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PasskeyOptionsDto>> PasskeyLoginOptions(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        return ToActionResult(await _passkeys.BeginLoginAsync(cancellationToken));
    }

    /// <summary>Vérifie la signature de l'appareil puis ouvre la session, comme une connexion externe.</summary>
    [AllowAnonymous]
    [HttpPost("passkey/login/verify")]
    [ProducesResponseType<PasskeySignInResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PasskeySignInResult>> PasskeyLoginVerify(
        [FromBody] PasskeyLoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _passkeys.CompleteLoginAsync(request, cancellationToken);
        if (!result.IsSuccess || result.Value is null)
        {
            await LogAsync("passkey.sign_in_failed", ct: cancellationToken);
            // Toujours 401, sans dire pourquoi : on ne révèle pas si la clé existe.
            return Problem(detail: result.Error, statusCode: StatusCodes.Status401Unauthorized);
        }

        await SignInUserAsync(result.Value.UserId, result.Value.Email);
        await LogAsync("passkey.signed_in", result.Value.UserId, ct: cancellationToken);
        return Ok(result.Value);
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

    /// <summary>Ouvre la session OCID (cookie) pour un utilisateur déjà authentifié.</summary>
    private Task SignInUserAsync(Guid userId, string? email)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Email, email ?? string.Empty),
            ],
            ExternalAuthenticationExtensions.ApplicationCookieScheme);
        return HttpContext.SignInAsync(
            ExternalAuthenticationExtensions.ApplicationCookieScheme, new ClaimsPrincipal(identity));
    }
}
