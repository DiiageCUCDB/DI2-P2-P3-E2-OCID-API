using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OCID.Api.Attributes;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;

namespace OCID.Api.Controllers;

/// <summary>Manages role assignments for users.</summary>
[Route("api/user-roles")]
[Produces("application/json")]
public sealed class UserRoleController : BaseController
{
    private readonly IUserRoleService _userRoles;

    public UserRoleController(IUserRoleService userRoles, ILogService logService) : base(logService)
        => _userRoles = userRoles;

    /// <summary>Filters and pages users assigned to a role.</summary>
    [HttpQuery("{roleId:guid}")]
    [ProducesResponseType<Paged<UserDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Paged<UserDto>>> QueryUsers(
        Guid roleId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query,
        CancellationToken cancellationToken)
        => ToActionResult(await _userRoles.QueryUsersAsync(roleId, query ?? new PageQuery(), cancellationToken));

    /// <summary>Assigns a role to a user. Repeating the request leaves the assignment unchanged.</summary>
    [HttpPut("{userId:guid}/{roleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        var result = await _userRoles.AssignAsync(userId, roleId, cancellationToken);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("user.role.assigned", ct: cancellationToken);
        return NoContent();
    }

    /// <summary>Removes a role assignment from a user.</summary>
    [HttpDelete("{userId:guid}/{roleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        var result = await _userRoles.RemoveAsync(userId, roleId, cancellationToken);
        if (!result.IsSuccess) return ToProblem(result);

        await LogAsync("user.role.removed", ct: cancellationToken);
        return NoContent();
    }
}