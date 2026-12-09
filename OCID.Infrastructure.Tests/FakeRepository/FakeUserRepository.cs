using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Tests.FakeRepository
{
    public sealed class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];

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

        public Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return GetByIdAsync(id, cancellationToken);
        }

        public Task<User> AddAsync(User user, CancellationToken cancellationToken = default)
        {
            Users.Add(user);
            return Task.FromResult(user);
        }

        public Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default)
        {
            user.UpdatedAt = DateTimeOffset.UtcNow;
            return Task.FromResult(user);
        }

        public Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var user = Users.FirstOrDefault(x => x.Id == id);
            if (user is not null) Users.Remove(user);
            return Task.CompletedTask;
        }
    }

}
