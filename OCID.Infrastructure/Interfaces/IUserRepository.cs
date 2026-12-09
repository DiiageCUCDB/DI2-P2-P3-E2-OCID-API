using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces
{
    /// <summary>
    /// Interface to access the user in the database
    /// </summary>
    public interface IUserRepository
    {
        /// <summary>
        /// Retrieves all users from the database using pagination.
        /// </summary>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A paginated list of users</returns>
        Task<Paged<User>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a user from the database using its identifier.
        /// </summary>
        /// <param name="id">The identifier of the user</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The user if found, otherwise null</returns>
        Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>Retrieves a user with direct and role-granted scopes loaded.</summary>
        Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds a new user in the database.
        /// </summary>
        /// <param name="user">The user you want to add</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The user saved in the database</returns>
        Task<User> AddAsync(User user, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates a user who's already in the database.
        /// </summary>
        /// <param name="user">The user you want to update</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The user modified in the database</returns>
        Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a user from the database.
        /// </summary>
        /// <param name="id">The identifier of the user you want to remove</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task RemoveAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
