using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Api.Controllers;

[Route("api/auth")]
[Produces("application/json")]
[Authorize]
public class MeController : BaseController
{
    private readonly IMeService _me;

    public MeController(IMeService me, ILogService logs) : base(logs) => _me = me;

    [HttpGet("me")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeDto>> GetMe(CancellationToken ct)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();
        return ToActionResult(await _me.GetMeAsync(userId, ct));
    }

    [HttpGet("me/security")]
    [ProducesResponseType<MeSecurityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeSecurityDto>> GetSecurity(CancellationToken ct)
    {
        if (CurrentUserId is not { } userId) return Unauthorized();
        return ToActionResult(await _me.GetSecurityAsync(userId, ct));
    }
}