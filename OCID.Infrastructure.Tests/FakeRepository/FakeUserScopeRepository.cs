using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Tests.FakeRepository
{
    public sealed class FakeUserScopeRepository : IUserScopeRepository
    {
        public List<UserScope> UserScopes { get; } = [];

        public Task<Paged<UserScope>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            var filtered = UserScopes.AsEnumerable();
            var total = filtered.Count();
            var items = filtered.Skip(query.Skip).Take(query.Take).ToList();
            return Task.FromResult(new Paged<UserScope>(items, total, query.Skip, query.Take));
        }

        public Task<Paged<UserScope>> GetByUserIdAsync(Guid userId, PageQuery query, CancellationToken cancellationToken = default)
        {
            var filtered = UserScopes.Where(x => x.UserId == userId);
            var total = filtered.Count();
            var items = filtered.Skip(query.Skip).Take(query.Take).ToList();
            return Task.FromResult(new Paged<UserScope>(items, total, query.Skip, query.Take));
        }

        public Task<Paged<UserScope>> GetByScopeIdAsync(Guid scopeId, PageQuery query,CancellationToken cancellationToken = default)
        {
            var filtered = UserScopes.Where(x => x.ScopeId == scopeId);
            var total = filtered.Count();
            var items = filtered.Skip(query.Skip).Take(query.Take).ToList();
            return Task.FromResult(new Paged<UserScope>(items, total, query.Skip, query.Take));
        }

        public Task<UserScope> AddAsync(UserScope scope, CancellationToken cancellationToken = default)
        {
            UserScopes.Add(scope);
            return Task.FromResult(scope);
        }

        public Task<UserScope> UpdateAsync( UserScope scope, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(scope);
        }

        public Task RemoveAsync(Guid userId, Guid scopeId, CancellationToken cancellationToken = default)
        {
            var scope = UserScopes.FirstOrDefault(x => x.UserId == userId && x.ScopeId == scopeId);
            if (scope is not null) UserScopes.Remove(scope);
            return Task.CompletedTask;
        }
    }

}
