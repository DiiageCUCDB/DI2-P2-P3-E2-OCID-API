using OCID.Application.Interfaces;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

public class LogService : ILogService
{
    private readonly ILogRepository _logRepository;

    public LogService(ILogRepository logRepository) => _logRepository = logRepository;

    public async Task<Guid> CreateAsync(
        string eventName,
        Guid? userId = null,
        Guid? applicationId = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(eventName))
            throw new ArgumentException("Event name is required.", nameof(eventName));

        var name = eventName.Trim();
        if (name.Length > 100)
            throw new ArgumentException("Event name too long (max 100).", nameof(eventName));

        var log = new LogEntry
        {
            Event = name,
            UserId = userId,
            ApplicationId = applicationId,
            IpAddress = ipAddress?.Length > 45 ? ipAddress[..45] : ipAddress
        };

        var created = await _logRepository.AddAsync(log, cancellationToken);
        return created.Id;
    }
}