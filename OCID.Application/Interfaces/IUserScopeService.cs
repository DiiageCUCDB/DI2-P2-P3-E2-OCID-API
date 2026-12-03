using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Application.Interfaces
{
    public interface IUserScopeService
    {
        /// <summary>
        /// Retrieves all user scopes using pagination.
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
        /// <returns>A paginated list of user scopes</returns>
        Task<Paged<UserScope>> GetByUserIdAsync(Guid userId, PageQuery query, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves all users assigned to a specific scope using pagination.
        /// </summary>
        /// <param name="scopeId">The identifier of the scope</param>
        /// <param name="query">The pagination and search parameters</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A paginated list of user scopes</returns>
        Task<Paged<UserScope>> GetByScopeIdAsync(Guid scopeId, PageQuery query, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a new user scope entry and returns its identifier.
        /// </summary>
        /// <param name="scope">The user scope you want to add</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The new scope's identifier</returns>
        Task<Guid> CreateAsync(UserScope scope, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing user scope entry and returns its identifier.
        /// </summary>
        /// <param name="scope">The user scope you want to update</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The updated scope's identifier</returns>
        Task<Guid> UpdateAsync(UserScope scope, CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a user scope entry from the database.
        /// </summary>
        /// <param name="scope">The user scope you want to remove</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task RemoveAsync(UserScope scope, CancellationToken cancellationToken = default);
    }
}
