using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;
using OCID.Infrastructure.Security;

namespace OCID.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<Paged<User>> GetAllAsync(PageQuery query, CancellationToken cancellationToken = default)
        {
            return await _userRepository.GetAllAsync(query, cancellationToken);
        }

        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _userRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<User?> GetByIdWithPermissionsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _userRepository.GetByIdWithPermissionsAsync(id, cancellationToken);
        }

        public async Task<Guid> CreateAsync(User user, string password, CancellationToken cancellationToken = default)
        {
            user.PasswordHash = PasswordHasher.Hash(password);
            var created = await _userRepository.AddAsync(user, cancellationToken);
            return created.Id;
        }

        public async Task<Guid> UpdateAsync(User user, CancellationToken cancellationToken = default)
        {
            var updated = await _userRepository.UpdateAsync(user, cancellationToken);
            return updated.Id;
        }

        public async Task RemoveAsync(User user, CancellationToken cancellationToken = default)
        {
            await _userRepository.RemoveAsync(user.Id, cancellationToken);
        }
    }
}
