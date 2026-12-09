using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Security;

namespace OCID.Application.Tests.FakeService
{
    public sealed class FakeUserService : IUserService
    {
        private readonly List<User> _users = [];

        public Task<Paged<User>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            var items = _users.Skip(query.Skip).Take(query.Take).ToList();
            return Task.FromResult(new Paged<User>(items, _users.Count, query.Skip, query.Take));
        }

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_users.FirstOrDefault(x => x.Id == id));
        }

        public Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return GetByIdAsync(id, cancellationToken);
        }

        public Task<Guid> CreateAsync(User user, string password, CancellationToken cancellationToken = default)
        {
            user.PasswordHash = PasswordHasher.Hash(password);
            _users.Add(user);
            return Task.FromResult(user.Id);
        }

        public Task<Guid> UpdateAsync(User user, CancellationToken cancellationToken = default)
        {
            var existing = _users.FirstOrDefault(x => x.Id == user.Id);
            if (existing is null) throw new KeyNotFoundException();

            existing.Email = user.Email;
            existing.PasswordHash = user.PasswordHash;
            existing.IsOverlord = user.IsOverlord;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            return Task.FromResult(user.Id);
        }

        public Task RemoveAsync(User user, CancellationToken cancellationToken = default)
        {
            _users.RemoveAll(x => x.Id == user.Id);
            return Task.CompletedTask;
        }
    }
}
