using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OCID.Api.Attributes;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Api.Controllers
{
    [ApiController]
    [Route("api/user-scopes")]
    public class UserScopeController : BaseController
    {
        private readonly IUserScopeService _userScopeService;

        public UserScopeController(IUserScopeService userScopeService, ILogService logService) : base(logService)
        {
            _userScopeService = userScopeService;
        }

        /// <summary>
        /// Retrieves all user scopes using pagination.
        /// </summary>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>A paginated list of user scopes</returns>
        [HttpQuery]
        [ProducesResponseType(typeof(Paged<UserScopeDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<Paged<UserScopeDto>>> GetAllAsync([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query, CancellationToken cancellationToken = default)
        {
            var result = await _userScopeService.GetAllAsync(query, cancellationToken);
            var response = new Paged<UserScopeDto>(result.Items.Select(MapToDto).ToList(), result.Total, result.Skip, result.Take);
            return Ok(response);
        }

        /// <summary>
        /// Retrieves all scopes assigned to a specific user using pagination.
        /// </summary>
        /// <param name="userId">The identifier of the user</param>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>A paginated list of user scopes</returns>
        [HttpQuery("user/{userId:guid}")]
        [ProducesResponseType(typeof(Paged<UserScopeDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<Paged<UserScopeDto>>> GetByUserIdAsync(Guid userId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query, CancellationToken cancellationToken = default)
        {
            var result = await _userScopeService.GetByUserIdAsync(userId, query, cancellationToken);
            var response = new Paged<UserScopeDto>(result.Items.Select(MapToDto).ToList(), result.Total, result.Skip, result.Take);
            return Ok(response);
        }

        /// <summary>
        /// Retrieves all users assigned to a specific scope using pagination.
        /// </summary>
        /// <param name="scopeId">The identifier of the scope</param>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>A paginated list of user scopes</returns>
        [HttpQuery("scope/{scopeId:guid}")]
        [ProducesResponseType(typeof(Paged<UserScopeDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<Paged<UserScopeDto>>> GetByScopeIdAsync(Guid scopeId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query, CancellationToken cancellationToken = default)
        {
            var result = await _userScopeService.GetByScopeIdAsync(scopeId, query, cancellationToken);
            var response = new Paged<UserScopeDto>( result.Items.Select(MapToDto).ToList(), result.Total, result.Skip, result.Take);
            return Ok(response);
        }

        /// <summary>
        /// Creates a new user scope entry in the database.
        /// </summary>
        /// <param name="request">The user scope information to create</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>The created user scope</returns>
        [HttpPost]
        [ProducesResponseType(typeof(UserScopeDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserScopeDto>> CreateAsync([FromBody] CreateUserScopeRequest request, CancellationToken cancellationToken = default)
        {
            var existing = await _userScopeService.GetByUserIdAsync(
                request.UserId,
                new PageQuery(skip: 0, take: PageQuery.MaxTake),
                cancellationToken);

            if (existing.Items.Any(x => x.ScopeId == request.ScopeId)) return Conflict("This user scope already exists.");

            var scope = new UserScope
            {
                UserId = request.UserId,
                ScopeId = request.ScopeId,
                GrantedById = request.GrantedById,
                GrantedAt = DateTimeOffset.UtcNow
            };

            await _userScopeService.CreateAsync(scope, cancellationToken);
            await LogAsync("UserScope.Created", ct: cancellationToken);

            return CreatedAtAction(nameof(GetByUserIdAsync), new { userId = scope.UserId }, MapToDto(scope));
        }

        /// <summary>
        /// Updates an existing user scope entry.
        /// </summary>
        /// <param name="userId">The identifier of the user</param>
        /// <param name="scopeId">The identifier of the scope</param>
        /// <param name="request">The updated user scope information</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>The updated user scope</returns>
        [HttpPut("{userId:guid}/{scopeId:guid}")]
        [ProducesResponseType(typeof(UserScopeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserScopeDto>> UpdateAsync(Guid userId, Guid scopeId, [FromBody] UpdateUserScopeRequest request, CancellationToken cancellationToken = default)
        {
            var result = await _userScopeService.GetByUserIdAsync(
                userId,
                new PageQuery(skip: 0, take: PageQuery.MaxTake),
                cancellationToken);

            var scope = result.Items.FirstOrDefault(x => x.ScopeId == scopeId);
            if (scope is null) return NotFound();

            scope.GrantedById = request.GrantedById;
            scope.DeactivatedAt = request.DeactivatedAt;
            await _userScopeService.UpdateAsync(scope, cancellationToken);
            await LogAsync("UserScope.Updated", ct: cancellationToken);

            return Ok(MapToDto(scope));
        }

        /// <summary>
        /// Removes a user scope entry from the database.
        /// </summary>
        /// <param name="userId">The identifier of the user</param>
        /// <param name="scopeId">The identifier of the scope</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>No content if the user scope was successfully removed</returns>
        [HttpDelete("{userId:guid}/{scopeId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RemoveAsync(Guid userId, Guid scopeId, CancellationToken cancellationToken = default)
        {
            var result = await _userScopeService.GetByUserIdAsync(
                userId,
                new PageQuery(skip: 0, take: PageQuery.MaxTake),
                cancellationToken);

            var scope = result.Items.FirstOrDefault(x => x.ScopeId == scopeId);
            if (scope is null) return NotFound();

            await _userScopeService.RemoveAsync(scope, cancellationToken);
            await LogAsync("UserScope.Deleted", ct: cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Maps a user scope entity to its API response DTO.
        /// </summary>
        /// <param name="scope">The user scope entity to map</param>
        /// <returns>The corresponding user scope DTO</returns>
        private static UserScopeDto MapToDto(UserScope scope)
        {
            return new UserScopeDto(
                scope.UserId,
                scope.ScopeId,
                scope.GrantedById,
                scope.GrantedAt,
                scope.DeactivatedAt);
        }
    }
}