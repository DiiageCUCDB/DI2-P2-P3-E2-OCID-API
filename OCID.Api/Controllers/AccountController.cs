using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.Account;

namespace OCID.Api.Controllers;

[Route("api/[controller]")]
[Produces("application/json")]
public class AccountController : BaseController
{
    private readonly IAccountService _me;

    public AccountController(IAccountService me, ILogService logs) : base(logs) => _me = me;

    [HttpGet("me")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MeDto>> GetMe(CancellationToken ct)
        => ToActionResult(await _me.GetMeAsync(ct));
}