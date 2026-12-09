using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Application.Interfaces
{
    public interface IUserService
    {
        /// <summary>
        /// Retrieves all users using pagination.
        /// </summary>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A paginated list of users</returns>
        Task<Paged<User>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a user using its identifier.
        /// </summary>
        /// <param name="id">The identifier of the user</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The user if found, otherwise null</returns>
        Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>Retrieves a user with direct and role-granted scopes loaded.</summary>
        Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a new user entry and returns its identifier.
        /// </summary>
        /// <param name="user">The user you want to add</param>
        /// <param name="password">The user's password before the hash</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The new user's identifier</returns>
        Task<Guid> CreateAsync(User user, string password, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing user entry and returns its identifier.
        /// </summary>
        /// <param name="user">The user you want to update</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The updated user's identifier</returns>
        Task<Guid> UpdateAsync(User user, CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a user entry from the database.
        /// </summary>
        /// <param name="user">The user you want to remove</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task RemoveAsync(User user, CancellationToken cancellationToken = default);
    }
}
