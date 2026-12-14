using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.Account;
using OCID.Domain.Dto.Passkeys;

namespace OCID.Api.Controllers;

[Route("api/[controller]")]
[Produces("application/json")]
public class AccountController : BaseController
{
    private readonly IAccountService _accountService;
    private readonly IPasskeyService _passkeys;

    public AccountController(IAccountService accountService, IPasskeyService passkeys, ILogService logs) : base(logs)
    {
        _accountService = accountService;
        _passkeys = passkeys;
    }

    [HttpGet("me")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeDto>> GetMe(CancellationToken ct)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();
        return ToActionResult(await _accountService.GetMeAsync(userId, ct));
    }

    [HttpGet("security")]
    [ProducesResponseType<MeSecurityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeSecurityDto>> GetSecurity(CancellationToken ct)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();
        return ToActionResult(await _accountService.GetSecurityAsync(userId, ct));
    }

    /// <summary>Passkeys enregistrées sur le compte connecté.</summary>
    [Authorize]
    [HttpGet("passkeys")]
    [ProducesResponseType<IReadOnlyList<PasskeyDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<PasskeyDto>>> GetPasskeys(CancellationToken ct)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();
        return ToActionResult(await _passkeys.ListAsync(userId, ct));
    }

    /// <summary>Retire une passkey du compte connecté.</summary>
    [Authorize]
    [HttpDelete("passkeys/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePasskey(Guid id, CancellationToken ct)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();

        var result = await _passkeys.DeleteAsync(userId, id, ct);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("passkey.removed", userId, ct: ct);
        return NoContent();
    }
}
