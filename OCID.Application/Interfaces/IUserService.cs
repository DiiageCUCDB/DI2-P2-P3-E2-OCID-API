using OCID.Domain.Dto;
using OCID.Application.Common;
using OCID.Domain.Dto.User;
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
        /// Replaces an existing user's profile details and assigned scopes.
        /// </summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="request">The profile and scope values to save.</param>
        /// <param name="grantedById">The user granting the scopes.</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>The updated user, or an error result.</returns>
        Task<ServiceResult<User>> UpdateAsync(
            Guid id,
            UpdateUserRequest request,
            Guid? grantedById,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes a user entry from the database.
        /// </summary>
        /// <param name="user">The user you want to remove</param>
        /// <param name="cancellationToken">The token to cancel the operation, initialized by default</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task RemoveAsync(User user, CancellationToken cancellationToken = default);
    }
}
