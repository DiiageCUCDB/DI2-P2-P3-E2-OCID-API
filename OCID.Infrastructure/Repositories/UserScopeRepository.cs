using Microsoft.EntityFrameworkCore;
using OCID.Domain.Dto;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories
{
    public class UserScopeRepository : IUserScopeRepository
    {
        private readonly IDbContextFactory<AppDbContext> _factory;

        public UserScopeRepository(IDbContextFactory<AppDbContext> factory)
        {
            _factory = factory;
        }

        public async Task<Paged<UserScope>> GetAllAsync(PageQuery query, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            var source = db.UserScopes.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Q))
            {
                var search = query.Q.Trim();
                source = source.Where(x => x.UserId.ToString().Contains(search) || x.ScopeId.ToString().Contains(search));
            }

            var total = await source.CountAsync(ct);
            var items = await source.OrderBy(x => x.UserId)
                .ThenBy(x => x.ScopeId)
                .Skip(query.Skip)
                .Take(query.Take)
                .ToListAsync(ct);

            return new Paged<UserScope>(items, total, query.Skip, query.Take);
        }

        public async Task<Paged<UserScope>> GetByUserIdAsync(Guid userId, PageQuery query, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            var source = db.UserScopes.AsNoTracking().Where(x => x.UserId == userId);
            var total = await source.CountAsync(ct);

            var items = await source.OrderBy(x => x.ScopeId)
                .Skip(query.Skip)
                .Take(query.Take)
                .ToListAsync(ct);

            return new Paged<UserScope>(items, total, query.Skip, query.Take);
        }

        public async Task<Paged<UserScope>> GetByScopeIdAsync(Guid scopeId, PageQuery query, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            var source = db.UserScopes.AsNoTracking().Where(x => x.ScopeId == scopeId);

            var total = await source.CountAsync(ct);
            var items = await source.OrderBy(x => x.UserId)
                .Skip(query.Skip)
                .Take(query.Take)
                .ToListAsync(ct);

            return new Paged<UserScope>(items, total, query.Skip, query.Take);
        }

        public async Task<UserScope> AddAsync(UserScope scope, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            db.UserScopes.Add(scope);
            await db.SaveChangesAsync(ct);
            return scope;
        }

        public async Task<UserScope> UpdateAsync(UserScope scope, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            db.UserScopes.Update(scope);
            await db.SaveChangesAsync(ct);
            return scope;
        }

        public async Task RemoveAsync(Guid userId, Guid scopeId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            var scope = await db.UserScopes.FindAsync(new object[] { userId, scopeId }, ct);

            if (scope is null) return;

            db.UserScopes.Remove(scope);
            await db.SaveChangesAsync(ct);
        }
    }
}
