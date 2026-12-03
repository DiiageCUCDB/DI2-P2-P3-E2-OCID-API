using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Role;
using OCID.Api.Attributes;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace OCID.Api.Controllers;

/// <summary>
/// CRUD des rôles.
/// </summary>
/// <remarks>
/// Le filtrage utilise le verbe HTTP <c>QUERY</c> (méthode sûre et idempotente qui accepte un corps) plutôt que
/// <c>GET</c> : <c>QUERY /api/roles</c> avec un corps JSON <see cref="PageQuery"/> (<c>{"q":"adm","skip":0,"take":20}</c>).
/// Le corps est facultatif : sans corps, la première page non filtrée est retournée.
/// </remarks>
[Route("api/roles")]
[Produces("application/json")]
public sealed class RolesController : BaseController
{
    private readonly IRoleService _roles;

    public RolesController(IRoleService roles, ILogService logService) : base(logService) => _roles = roles;

    /// <summary>Filtre et pagine les rôles (verbe <c>QUERY</c>).</summary>
    /// <param name="query">Texte recherché (nom ou description), décalage et taille de page. Facultatif.</param>
    /// <param name="ct">Jeton d'annulation de la requête.</param>
    [HttpQuery]
    [ProducesResponseType<Paged<RoleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Paged<RoleDto>>> Query(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query,
        CancellationToken ct)
        => Ok(await _roles.QueryAsync(query ?? new PageQuery(), ct));

    /// <summary>Retourne un rôle.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<RoleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleDto>> GetById(Guid id, CancellationToken ct)
        => ToActionResult(await _roles.GetAsync(id, ct));

    /// <summary>Crée un rôle.</summary>
    [HttpPost]
    [ProducesResponseType<RoleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleDto>> Create([FromBody] SaveRoleRequest request, CancellationToken ct)
    {
        var result = await _roles.CreateAsync(request, ct);
        if (!result.IsSuccess) return ToActionResult(result);

        await LogAsync("role.created", ct: ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Remplace un rôle (nom, description et scopes).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<RoleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleDto>> Update(Guid id, [FromBody] SaveRoleRequest request, CancellationToken ct)
    {
        var result = await _roles.UpdateAsync(id, request, ct);
        if (result.IsSuccess) await LogAsync("role.updated", ct: ct);

        return ToActionResult(result);
    }

    /// <summary>Supprime un rôle qui n'est attribué à aucun utilisateur.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _roles.DeleteAsync(id, ct);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("role.deleted", ct: ct);
        return NoContent();
    }
}
