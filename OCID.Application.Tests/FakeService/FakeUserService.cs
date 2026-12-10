using OCID.Application.Interfaces;
using OCID.Application.Common;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;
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

        public Task<ServiceResult<User>> UpdateAsync(
            Guid id,
            UpdateUserRequest request,
            Guid? grantedById,
            CancellationToken cancellationToken = default)
        {
            var existing = _users.FirstOrDefault(x => x.Id == id);
            if (existing is null)
                return Task.FromResult(ServiceResult<User>.NotFound($"User '{id}' not found."));

            existing.Email = request.Email;
            existing.IsDisabled = request.IsDisabled;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            existing.UserScopes = (request.Scopes ?? [])
                .Select(name =>
                {
                    var scope = new Scope { Name = name };
                    return new UserScope
                    {
                        UserId = existing.Id,
                        ScopeId = scope.Id,
                        GrantedById = grantedById,
                        Scope = scope
                    };
                })
                .ToList();
            return Task.FromResult(ServiceResult<User>.Ok(existing));
        }

        public Task RemoveAsync(User user, CancellationToken cancellationToken = default)
        {
            _users.RemoveAll(x => x.Id == user.Id);
            return Task.CompletedTask;
        }
    }
}
