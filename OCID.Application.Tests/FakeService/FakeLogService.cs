using OCID.Application.Interfaces;

namespace OCID.Application.Tests.FakeService
{
    public sealed class FakeLogService : ILogService
    {
        public List<string> Events { get; } = [];

        public Task<Guid> CreateAsync(string eventName, Guid? userId = null, Guid? applicationId = null, string? ipAddress = null, CancellationToken cancellationToken = default)
        {
            Events.Add(eventName);
            return Task.FromResult(Guid.NewGuid());
        }
    }
}
