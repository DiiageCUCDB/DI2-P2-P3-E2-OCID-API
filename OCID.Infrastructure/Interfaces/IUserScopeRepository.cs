using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces
{
    /// <summary>
    /// Interface to access the user's scope in the database
    /// </summary>
    public interface IUserScopeRepository
    {
        /// <summary>
        /// Retrieves all user scopes from the database using pagination.
        /// </summary>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A paginated list of user scopes</returns>
        Task<Paged<UserScope>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all scopes assigned to a specific user using pagination.
        /// </summary>
        /// <param name="userId">The identifier of the user</param>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A paginated list of scopes assigned to the user</returns>
        Task<Paged<UserScope>> GetByUserIdAsync(Guid userId, PageQuery query, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all users assigned to a specific scope using pagination.
        /// </summary>
        /// <param name="scopeId">The identifier of the scope</param>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A paginated list of users assigned to the scope</returns>
        Task<Paged<UserScope>> GetByScopeIdAsync(Guid scopeId, PageQuery query, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds a new user's scope in the database.
        /// </summary>
        /// <param name="scope">The user's scope you want to add</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The user's scope saved in the database</returns>
        Task<UserScope> AddAsync(UserScope scope, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing user's scope in the database.
        /// </summary>
        /// <param name="scope">The user's scope you want to update</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The updated user's scope</returns>
        Task<UserScope> UpdateAsync(UserScope scope, CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a user's scope from the database.
        /// </summary>
        /// <param name="userId">The identifier of the user</param>
        /// <param name="scopeId">The identifier of the scope</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task RemoveAsync(Guid userId, Guid scopeId, CancellationToken cancellationToken = default);
    }
}
