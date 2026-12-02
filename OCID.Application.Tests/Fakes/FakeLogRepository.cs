using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Tests.Fakes;

internal sealed class FakeLogRepository : ILogRepository
{
    public List<LogEntry> Logs { get; } = [];
    public string? LastSearch { get; private set; }
    public int LastSkip { get; private set; }
    public int LastTake { get; private set; }

    public Task<(IReadOnlyList<LogEntry> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken cancellationToken = default)
    {
        LastSearch = search;
        LastSkip = skip;
        LastTake = take;

        var filtered = Logs
            .Where(log => search is null || log.Event.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(log => log.Timestamp)
            .ThenBy(log => log.Id)
            .ToList();

        IReadOnlyList<LogEntry> page = filtered.Skip(skip).Take(take).ToList();
        return Task.FromResult((page, filtered.Count));
    }

    public Task<LogEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Logs.FirstOrDefault(log => log.Id == id));

    public Task<LogEntry> AddAsync(LogEntry log, CancellationToken cancellationToken = default)
    {
        Logs.Add(log);
        return Task.FromResult(log);
    }
}