using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services
{
    public class UserScopeService : IUserScopeService
    {
        private readonly IUserScopeRepository _userScopeRepository;

        public UserScopeService(IUserScopeRepository userScopeRepository)
        {
            _userScopeRepository = userScopeRepository;
        }

        public async Task<Paged<UserScope>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            return await _userScopeRepository.GetAllAsync(query, cancellationToken);
        }

        public async Task<Paged<UserScope>> GetByUserIdAsync( Guid userId, PageQuery query, CancellationToken cancellationToken = default)
        {
            return await _userScopeRepository.GetByUserIdAsync( userId, query, cancellationToken);
        }

        public async Task<Paged<UserScope>> GetByScopeIdAsync( Guid scopeId, PageQuery query, CancellationToken cancellationToken = default)
        {
            return await _userScopeRepository.GetByScopeIdAsync(scopeId, query, cancellationToken);
        }

        public async Task<Guid> CreateAsync(UserScope scope, CancellationToken cancellationToken = default)
        {
            var created = await _userScopeRepository.AddAsync(scope, cancellationToken);
            return created.ScopeId;
        }

        public async Task<Guid> UpdateAsync(UserScope scope, CancellationToken cancellationToken = default)
        {
            var updated = await _userScopeRepository.UpdateAsync(scope, cancellationToken);
            return updated.ScopeId;
        }

        public async Task RemoveAsync(UserScope scope, CancellationToken cancellationToken = default)
        {
            await _userScopeRepository.RemoveAsync(scope.UserId, scope.ScopeId, cancellationToken);
        }
    }
}
