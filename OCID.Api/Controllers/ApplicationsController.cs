using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OCID.Api.Attributes;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Applications;

namespace OCID.Api.Controllers;

/// <summary>
/// CRUD des applications clientes OAuth/OIDC.
/// </summary>
/// <remarks>
/// Le filtrage utilise le verbe <c>QUERY</c> (comme <c>/api/roles</c>) : <c>QUERY /api/applications</c> avec un corps
/// <see cref="PageQuery"/> facultatif. Le secret d'un client confidentiel n'est renvoyé qu'à la création et à la
/// régénération (<c>POST /api/applications/{id}/secret</c>), avec <c>Cache-Control: no-store</c>.
/// </remarks>
[Route("api/applications")]
[Produces("application/json")]
public sealed class ApplicationsController : BaseController
{
    private readonly IApplicationService _applications;

    public ApplicationsController(IApplicationService applications, ILogService logService) : base(logService)
        => _applications = applications;

    /// <summary>Filtre (nom ou client id) et pagine les applications (verbe <c>QUERY</c>).</summary>
    /// <param name="query">Texte recherché, décalage et taille de page. Facultatif.</param>
    /// <param name="ct">Jeton d'annulation de la requête.</param>
    [HttpQuery]
    [ProducesResponseType<Paged<ApplicationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Paged<ApplicationDto>>> Query(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query,
        CancellationToken ct)
        => Ok(await _applications.QueryAsync(query ?? new PageQuery(), ct));

    /// <summary>Retourne une application.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ApplicationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationDto>> GetById(Guid id, CancellationToken ct)
        => ToActionResult(await _applications.GetAsync(id, ct));

    /// <summary>Crée une application ; le secret éventuel n'est renvoyé que dans cette réponse.</summary>
    [HttpPost]
    [ProducesResponseType<ApplicationCredentialsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationCredentialsDto>> Create(
        [FromBody] CreateApplicationRequest request, CancellationToken ct)
    {
        var result = await _applications.CreateAsync(request, ct);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("application.created", ct: ct);
        Response.Headers.CacheControl = "no-store";
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Application.Id }, result.Value);
    }

    /// <summary>Remplace une application (nom, first-party, URI de redirection et scopes).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApplicationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationDto>> Update(
        Guid id, [FromBody] UpdateApplicationRequest request, CancellationToken ct)
    {
        var result = await _applications.UpdateAsync(id, request, ct);
        if (result.IsSuccess) await LogAsync("application.updated", ct: ct);

        return ToActionResult(result);
    }

    /// <summary>Génère un nouveau secret pour un client confidentiel (l'ancien est invalidé).</summary>
    [HttpPost("{id:guid}/secret")]
    [ProducesResponseType<ApplicationCredentialsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationCredentialsDto>> RegenerateSecret(Guid id, CancellationToken ct)
    {
        var result = await _applications.RegenerateSecretAsync(id, ct);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("application.secret_regenerated", ct: ct);
        Response.Headers.CacheControl = "no-store";
        return Ok(result.Value);
    }

    /// <summary>Supprime une application, ses URI, ses scopes et ses jetons.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _applications.DeleteAsync(id, ct);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("application.deleted", ct: ct);
        return NoContent();
    }
}
