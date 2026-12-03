using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Application.Tests.FakeService
{
    public sealed class FakeLogService : ILogService
    {
        public List<string> Events { get; } = [];

        public Task<Paged<LogDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default)
            => Task.FromResult(new Paged<LogDto>([], 0, query.Skip, query.Take));

        public Task<ServiceResult<LogDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(ServiceResult<LogDto>.NotFound($"Log '{id}' not found."));

        public Task<Guid> CreateAsync(string eventName, Guid? userId = null, Guid? applicationId = null, string? ipAddress = null, CancellationToken cancellationToken = default)
        {
            Events.Add(eventName);
            return Task.FromResult(Guid.NewGuid());
        }
    }
}
