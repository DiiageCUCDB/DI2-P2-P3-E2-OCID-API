using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Api.Controllers;

[Route("api/auth")]
[Produces("application/json")]
public class MeController : BaseController
{
    private readonly IMeService _me;

    public MeController(IMeService me, ILogService logs) : base(logs) => _me = me;

    [HttpGet("me")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MeDto>> GetMe(CancellationToken ct)
        => ToActionResult(await _me.GetMeAsync(ct));
}