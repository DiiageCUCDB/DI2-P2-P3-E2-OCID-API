using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OCID.Api.Attributes;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Api.Controllers
{
    /// <summary>
    /// Controller for users
    /// </summary>
    [ApiController]
    [Route("api/users")]
    public class UserController : BaseController
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService, ILogService logService) : base(logService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Retrieves all users using pagination.
        /// </summary>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>A paginated list of users</returns>
        [HttpQuery]
        [ProducesResponseType(typeof(Paged<UserDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<Paged<UserDto>>> GetAllAsync([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PageQuery? query, CancellationToken cancellationToken = default)
        {
            var result = await _userService.GetAllAsync(query ?? new PageQuery(), cancellationToken);
            var response = new Paged<UserDto>(result.Items.Select(MapToDto).ToList(), result.Total, result.Skip, result.Take);
            return Ok(response);
        }

        /// <summary>
        /// Retrieves a user using its identifier.
        /// </summary>
        /// <param name="id">The identifier of the user</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>The requested user</returns>
        [HttpGet("{id:guid}", Name = "GetUserById")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var user = await _userService.GetByIdAsync(id, cancellationToken);
            if (user is null) return NotFound();
            return Ok(MapToDto(user));
        }

        /// <summary>
        /// Creates a new user in the database.
        /// </summary>
        /// <param name="request">The user information to create</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>The created user</returns>
        [HttpPost]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserDto>> CreateAsync([FromBody] CreateUserRequest request, CancellationToken cancellationToken = default)
        {
            var user = new User
            {
                Email = request.Email,
                IsOverlord = request.IsOverlord
            };

            var id = await _userService.CreateAsync(user, request.Password, cancellationToken);
            await LogAsync("User.Created", ct: cancellationToken);

            var createdUser = await _userService.GetByIdAsync(id, cancellationToken);
            if (createdUser is null) return Problem("The user was created but could not be retrieved.");

            return CreatedAtRoute("GetUserById", new { id }, MapToDto(createdUser));
        }

        /// <summary>
        /// Updates an existing user in the database.
        /// </summary>
        /// <param name="id">The identifier of the user to update</param>
        /// <param name="request">The updated user information</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>The updated user</returns>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserDto>> UpdateAsync(Guid id, [FromBody] UpdateUserRequest request,CancellationToken cancellationToken = default)
        {
            var user = await _userService.GetByIdAsync(id, cancellationToken);
            if (user is null) return NotFound();

            user.Email = request.Email;
            user.IsOverlord = request.IsOverlord;
            await _userService.UpdateAsync(user, cancellationToken);
            await LogAsync("User.Updated", ct: cancellationToken);

            return Ok(MapToDto(user));
        }

        /// <summary>
        /// Removes a user from the database.
        /// </summary>
        /// <param name="id">The identifier of the user to remove</param>
        /// <param name="cancellationToken">The token to cancel the operation</param>
        /// <returns>No content if the user was successfully removed</returns>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var user = await _userService.GetByIdAsync(id, cancellationToken);
            if (user is null) return NotFound();

            await _userService.RemoveAsync(user, cancellationToken);
            await LogAsync("User.Deleted", userId: id, ct: cancellationToken);

            return NoContent();
        }

        /// <summary>
        /// Maps a user entity to its API response DTO.
        /// </summary>
        /// <param name="user">The user entity to map</param>
        /// <returns>The corresponding user DTO</returns>
        private static UserDto MapToDto(User user)
        {
            return new UserDto(
                user.Id,
                user.Email,
                user.IsOverlord,
                user.CreatedAt,
                user.UpdatedAt);
        }
    }
}
