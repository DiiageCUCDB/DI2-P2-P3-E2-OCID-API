using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces;

public interface ILogRepository
{
    Task<(IReadOnlyList<LogEntry> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken cancellationToken = default);
    Task<LogEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LogEntry> AddAsync(LogEntry log, CancellationToken cancellationToken = default);
}