using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OCID.Api.Attributes;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Api.Controllers;

/// <summary>Read-only endpoints for audit logs.</summary>
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class LogsController : BaseController
{
    private readonly ILogService _logs;

    public LogsController(ILogService logs) : base(logs) => _logs = logs;

    /// <summary>Filters and pages audit logs by event name.</summary>
    [HttpQuery]
    [ProducesResponseType<Paged<LogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Paged<LogDto>>> Query(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query,
        CancellationToken ct)
        => Ok(await _logs.QueryAsync(query ?? new PageQuery(), ct));

    /// <summary>Returns a log entry.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<LogDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LogDto>> GetById(Guid id, CancellationToken ct)
        => ToActionResult(await _logs.GetAsync(id, ct));
}