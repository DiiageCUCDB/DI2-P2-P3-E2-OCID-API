using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Api.Controllers;

/// <summary>
/// Read-only endpoints for audit auth.
/// </summary>
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class AuthController : BaseController
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth, ILogService logs) : base(logs) => _auth = auth;

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest r)
    {
        var res = await _auth.LoginAsync(r);
        return res is null ? Unauthorized() : Ok(res);
    }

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
    public async Task<IActionResult> Confirm(CodeRequest r) =>
        await _auth.ConfirmAsync(MfaToken, r.Code) ? Ok() : Unauthorized();

    /// <summary>
    /// Connexions suivantes : valide le code TOTP.
    /// </summary>
    [HttpPost("2mfa/verify")]
    public async Task<IActionResult> Verify(CodeRequest r) =>
        await _auth.VerifyAsync(MfaToken, r.Code) ? Ok() : Unauthorized();

    private string MfaToken =>
        Request.Headers.Authorization.ToString().Replace("Bearer ", "");
}