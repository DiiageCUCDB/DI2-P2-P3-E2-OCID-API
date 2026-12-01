using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Application.Tests.FakeService
{
    public sealed class FakeUserScopeService : IUserScopeService
    {
        private readonly List<UserScope> _userScopes = [];

        public Task<Paged<UserScope>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            var items = _userScopes.Skip(query.Skip) .Take(query.Take).ToList();
            return Task.FromResult(new Paged<UserScope>(items, _userScopes.Count, query.Skip, query.Take));
        }

        public Task<Paged<UserScope>> GetByUserIdAsync(Guid userId, PageQuery query, CancellationToken cancellationToken = default)
        {
            var filtered = _userScopes.Where(x => x.UserId == userId).ToList();
            return Task.FromResult(new Paged<UserScope>(
                    filtered.Skip(query.Skip).Take(query.Take).ToList(),
                    filtered.Count,
                    query.Skip,
                    query.Take)
                );
        }

        public Task<Paged<UserScope>> GetByScopeIdAsync(Guid scopeId, PageQuery query, CancellationToken cancellationToken = default)
        {
            var filtered = _userScopes.Where(x => x.ScopeId == scopeId).ToList();
            return Task.FromResult(new Paged<UserScope>(
                    filtered.Skip(query.Skip).Take(query.Take).ToList(),
                    filtered.Count,
                    query.Skip,
                    query.Take)
                );
        }

        public Task<Guid> CreateAsync(UserScope userScope, CancellationToken cancellationToken = default)
        {
            _userScopes.Add(userScope);
            return Task.FromResult(userScope.ScopeId);
        }

        public Task<Guid> UpdateAsync(UserScope userScope, CancellationToken cancellationToken = default)
        {
            var existing = _userScopes.FirstOrDefault( x => x.UserId == userScope.UserId && x.ScopeId == userScope.ScopeId);
            if (existing is null) throw new KeyNotFoundException();

            existing.GrantedById = userScope.GrantedById;
            existing.GrantedAt = userScope.GrantedAt;
            existing.DeactivatedAt = userScope.DeactivatedAt;
            return Task.FromResult(userScope.ScopeId);
        }

        public Task RemoveAsync(UserScope userScope, CancellationToken cancellationToken = default)
        {
            _userScopes.RemoveAll(x => x.UserId == userScope.UserId && x.ScopeId == userScope.ScopeId);
            return Task.CompletedTask;
        }
    }
}
