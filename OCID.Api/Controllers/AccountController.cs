using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.Account;

namespace OCID.Api.Controllers;

[Route("api/[controller]")]
[Produces("application/json")]
public class AccountController : BaseController
{
    private readonly IAccountService _accountService;

    public AccountController(IAccountService accountService, ILogService logs) : base(logs) => _accountService = accountService;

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
}