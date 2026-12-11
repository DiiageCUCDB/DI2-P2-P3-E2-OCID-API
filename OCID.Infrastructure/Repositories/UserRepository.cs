using Microsoft.EntityFrameworkCore;
using OCID.Domain.Dto;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IDbContextFactory<AppDbContext> _factory;

        public UserRepository(IDbContextFactory<AppDbContext> factory)
        {
            _factory = factory;
        }

        public async Task<Paged<User>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var source = db.Users.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Q))
            {
                var search = query.Q.Trim();
                source = source.Where(x =>x.Email.Contains(search) || x.Id.ToString().Contains(search));
            }

            var total = await source.CountAsync(cancellationToken);
            var items = await source.OrderBy(x => x.Email)
                .Include(x => x.UserScopes).ThenInclude(x => x.Scope)
                .Skip(query.Skip)
                .Take(query.Take)
                .ToListAsync(cancellationToken);

            return new Paged<User>(items, total,query.Skip, query.Take);
        }

        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await LoadWithScopes(db, id).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await db.Users.AsNoTracking()
                .AsSplitQuery()
                .Include(user => user.UserScopes)
                .ThenInclude(userScope => userScope.Scope)
                .Include(user => user.UserRoles)
                .ThenInclude(userRole => userRole.Role)
                .ThenInclude(role => role.RoleScopes)
                .ThenInclude(roleScope => roleScope.Scope)
                .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
        }

        public async Task<IReadOnlyList<Scope>> GetScopesByNamesAsync(
            IReadOnlyCollection<string> names, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            if (names.Count == 0) return [];

            return await db.Scopes.AsNoTracking().Where(scope => names.Contains(scope.Name)).ToListAsync(cancellationToken);
        }

        public async Task<User?> UpdateAsync(
            Guid id,
            string email,
            bool isDisabled,
            IReadOnlyCollection<Guid> scopeIds,
            Guid? grantedById,
            CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var user = await db.Users
                .Include(x => x.UserScopes)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (user is null) return null;

            user.Email = email;
            user.IsDisabled = isDisabled;
            user.UpdatedAt = DateTimeOffset.UtcNow;

            var requestedScopeIds = scopeIds.ToHashSet();
            var toRemove = user.UserScopes.Where(userScope => !requestedScopeIds.Contains(userScope.ScopeId)).ToList();
            db.UserScopes.RemoveRange(toRemove);

            var existingScopeIds = user.UserScopes.Select(userScope => userScope.ScopeId).ToHashSet();
            foreach (var scopeId in requestedScopeIds.Where(scopeId => !existingScopeIds.Contains(scopeId)))
            {
                db.UserScopes.Add(new UserScope
                {
                    UserId = user.Id,
                    ScopeId = scopeId,
                    GrantedById = grantedById,
                    GrantedAt = DateTimeOffset.UtcNow
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return await LoadWithScopes(db, id).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var user = await db.Users.FindAsync(new object[] { id }, cancellationToken);

            if (user is null)return;

            db.Users.Remove(user);
            await db.SaveChangesAsync(cancellationToken);
        }

        private static IQueryable<User> LoadWithScopes(AppDbContext db, Guid id) =>
            db.Users
                .AsNoTracking()
                .Include(user => user.UserScopes).ThenInclude(userScope => userScope.Scope)
                .Where(user => user.Id == id);
    }
}