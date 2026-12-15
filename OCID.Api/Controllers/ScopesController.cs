using Microsoft.AspNetCore.Mvc;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Api.Controllers;

// shortcut: routes sans [Authorize], à protéger dès qu'un schéma d'authentification est configuré
/// <summary>Consultation des scopes (lecture seule : pas de route de création, modification ni suppression).</summary>
[Route("api/scopes")]
public class ScopesController : BaseController
{
    private readonly IScopeService _scopeService;

    public ScopesController(IScopeService scopeService, ILogService logService) : base(logService) =>
        _scopeService = scopeService;

    /// <summary>Renvoie tous les scopes, triés par nom.</summary>
    /// <response code="200">Tous les scopes (liste vide si aucun).</response>
    [HttpGet]
    [ProducesResponseType<List<ScopeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ScopeResponse>>> GetAll(CancellationToken ct) =>
        await _scopeService.GetAllAsync(cancellationToken: ct);

    /// <summary>Recherche des scopes par filtres, triés par nom.</summary>
    /// <remarks>
    /// Verbe HTTP <c>QUERY</c> : les filtres sont envoyés dans le corps JSON (<c>{"name": "users"}</c>).
    /// Chaque filtre cherche le texte dans le champ ; un filtre absent est ignoré, un corps <c>{}</c> renvoie tous les scopes.
    /// Pas de pagination : tous les résultats sont renvoyés.
    /// </remarks>
    /// <response code="200">Scopes correspondant aux filtres (liste vide si aucun).</response>
    /// <response code="400">Filtre trop long (nom : 100 caractères maximum, description : 500).</response>
    [AcceptVerbs("QUERY")]
    [ProducesResponseType<List<ScopeResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ScopeResponse>>> Search(ScopeFilter filter, CancellationToken ct) =>
        await _scopeService.GetAllAsync(filter, ct);

    /// <summary>Renvoie un scope par son identifiant.</summary>
    /// <response code="200">Le scope.</response>
    /// <response code="404">Aucun scope avec cet identifiant.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ScopeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ScopeResponse>> GetById(Guid id, CancellationToken ct)
    {
        var scope = await _scopeService.GetByIdAsync(id, ct);
        return scope is null ? NotFound() : scope;
    }
}
