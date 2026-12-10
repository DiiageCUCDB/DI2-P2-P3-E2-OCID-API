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
                .Skip(query.Skip)
                .Take(query.Take)
                .ToListAsync(cancellationToken);

            return new Paged<User>(items, total,query.Skip, query.Take);
        }

        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await db.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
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

        public async Task<User> AddAsync(User user, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);
            return user;
        }

        public async Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            user.UpdatedAt = DateTimeOffset.UtcNow;
            db.Users.Update(user);
            await db.SaveChangesAsync(cancellationToken);
            return user;
        }

        public async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var user = await db.Users.FindAsync(new object[] { id }, cancellationToken);

            if (user is null)return;

            db.Users.Remove(user);
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}