using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class LogRepository : ILogRepository
{
    private readonly AppDbContext _db;

    public LogRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<LogEntry> Items, int Total)> QueryAsync(
        string? search, int skip, int take, CancellationToken ct = default)
    {
        var query = _db.Logs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(log => log.Event.Contains(search));

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(log => log.Timestamp)
            .ThenBy(log => log.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<LogEntry?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Logs.AsNoTracking().FirstOrDefaultAsync(log => log.Id == id, ct);

    public async Task<LogEntry> AddAsync(LogEntry log, CancellationToken ct = default)
    {
        _db.Logs.Add(log);
        await _db.SaveChangesAsync(ct);
        return log;
    }
}