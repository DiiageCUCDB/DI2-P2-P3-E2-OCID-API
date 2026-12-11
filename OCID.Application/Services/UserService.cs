using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;
using OCID.Domain.Dto.User;

namespace OCID.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<Paged<User>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            return await _userRepository.GetAllAsync(query, cancellationToken);
        }

        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _userRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _userRepository.GetByIdWithPermissionsAsync(id, cancellationToken);
        }
        public async Task<ServiceResult<User>> UpdateAsync(
            Guid id,
            UpdateUserRequest request,
            Guid? grantedById,
            CancellationToken cancellationToken = default)
        {
            if (await _userRepository.GetByIdAsync(id, cancellationToken) is null)
                return ServiceResult<User>.NotFound($"User '{id}' not found.");

            var scopeNames = (request.Scopes ?? [])
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();
            var scopes = await _userRepository.GetScopesByNamesAsync(scopeNames, cancellationToken);
            var unknownScopes = scopeNames.Except(scopes.Select(scope => scope.Name), StringComparer.Ordinal).ToList();
            if (unknownScopes.Count > 0)
                return ServiceResult<User>.Invalid($"Unknown scope(s): {string.Join(", ", unknownScopes)}.");

            var updated = await _userRepository.UpdateAsync(
                id,
                request.Email,
                request.IsDisabled,
                scopes.Select(scope => scope.Id).ToList(),
                grantedById,
                cancellationToken);

            return updated is null
                ? ServiceResult<User>.NotFound($"User '{id}' not found.")
                : ServiceResult<User>.Ok(updated);
        }

        public async Task RemoveAsync(User user, CancellationToken cancellationToken = default)
        {
            await _userRepository.RemoveAsync(user.Id, cancellationToken);
        }
    }
}
