using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

public class LogService : ILogService
{
    private readonly ILogRepository _logRepository;

    public LogService(ILogRepository logRepository) => _logRepository = logRepository;

    public async Task<Paged<LogDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default)
    {
        var search = string.IsNullOrWhiteSpace(query.Q) ? null : query.Q.Trim();
        var (logs, total) = await _logRepository.QueryAsync(search, query.Skip, query.Take, cancellationToken);

        return new Paged<LogDto>(logs.Select(ToDto).ToList(), total, query.Skip, query.Take);
    }

    public async Task<ServiceResult<LogDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var log = await _logRepository.GetByIdAsync(id, cancellationToken);
        return log is null
            ? ServiceResult<LogDto>.NotFound($"Log '{id}' not found.")
            : ServiceResult<LogDto>.Ok(ToDto(log));
    }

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

    private static LogDto ToDto(LogEntry log) => new(
        log.Id,
        log.Event,
        log.Timestamp,
        log.UserId,
        log.ApplicationId,
        log.IpAddress);
}