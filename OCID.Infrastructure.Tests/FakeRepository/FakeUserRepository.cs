using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Tests.FakeRepository
{
    public sealed class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];
        public List<Scope> Scopes { get; } = [];

        public Task<Paged<User>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            var filtered = Users.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(query.Q))
            {
                filtered = filtered.Where(x =>x.Email.Contains(query.Q, StringComparison.OrdinalIgnoreCase));
            }

            var total = filtered.Count();
            var items = filtered.OrderBy(x => x.Email)
                .Skip(query.Skip)
                .Take(query.Take)
                .ToList();

            return Task.FromResult(new Paged<User>(items, total, query.Skip, query.Take));
        }

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Users.FirstOrDefault(x => x.Id == id));
        }

        public Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
            IReadOnlyCollection<string> names, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Scope>>(Scopes.Where(scope => names.Contains(scope.Name)).ToList());
        }

        public Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return GetByIdAsync(id, cancellationToken);
        }

        public Task<User> AddAsync(User user, CancellationToken cancellationToken = default)
        {
            Users.Add(user);
            return Task.FromResult(user);
        }

        public Task<User?> UpdateAsync(
            Guid id,
            string email,
            bool isDisabled,
            IReadOnlyCollection<Guid> scopeIds,
            Guid? grantedById,
            CancellationToken cancellationToken = default)
        {
            var user = Users.FirstOrDefault(x => x.Id == id);
            if (user is null) return Task.FromResult<User?>(null);

            user.Email = email;
            user.IsDisabled = isDisabled;
            user.UpdatedAt = DateTimeOffset.UtcNow;
            user.UserScopes = scopeIds.Select(scopeId =>
            {
                var scope = Scopes.Single(x => x.Id == scopeId);
                return new UserScope
                {
                    UserId = id,
                    ScopeId = scopeId,
                    GrantedById = grantedById,
                    Scope = scope
                };
            }).ToList();
            return Task.FromResult<User?>(user);
        }

        public Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var user = Users.FirstOrDefault(x => x.Id == id);
            if (user is not null) Users.Remove(user);
            return Task.CompletedTask;
        }
    }

}
