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

        /// <summary>Returns the scopes whose names appear in <paramref name="names"/>.</summary>
        Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
            IReadOnlyCollection<string> names, CancellationToken cancellationToken = default);

        /// <summary>Retrieves a user with direct and role-granted scopes loaded.</summary>
        Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Replaces a user's profile data and assigned scopes.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="email">The user's email.</param>
        /// <param name="isDisabled">Whether the account is disabled.</param>
        /// <param name="scopeIds">The identifiers of scopes to assign.</param>
        /// <param name="grantedById">The user granting the scopes.</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The updated user, or null if it does not exist.</returns>
        Task<User?> UpdateAsync(
            Guid id,
            string email,
            bool isDisabled,
            IReadOnlyCollection<Guid> scopeIds,
            Guid? grantedById,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a user from the database.
        /// </summary>
        /// <param name="id">The identifier of the user you want to remove</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task RemoveAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
