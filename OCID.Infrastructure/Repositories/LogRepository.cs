using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Infrastructure.Repositories;

public class LogRepository : ILogRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public LogRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<LogEntry> AddAsync(LogEntry log, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Logs.Add(log);
        await db.SaveChangesAsync(ct);
        return log;
    }
}