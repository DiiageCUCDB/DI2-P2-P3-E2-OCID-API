using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces;

public interface ILogRepository
{
    Task<LogEntry> AddAsync(LogEntry log, CancellationToken cancellationToken = default);
}