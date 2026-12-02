using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Api.Tests.Fakes;

/// <summary>Service de journal d'audit qui mémorise les événements écrits (et peut simuler une panne).</summary>
internal sealed class SpyLogService : ILogService
{
    public static readonly LogDto Sample = new(
        Guid.Parse("018f0000-0000-7000-8000-000000000002"),
        "user.created",
        DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
        null,
        null,
        null);

    public List<string> Events { get; } = [];
    public bool ThrowOnCreate { get; set; }
    public Paged<LogDto> QueryResult { get; set; } = new([Sample], 1, 0, PageQuery.DefaultTake);
    public ServiceResult<LogDto> GetResult { get; set; } = ServiceResult<LogDto>.Ok(Sample);
    public PageQuery? LastQuery { get; private set; }
    public Guid? LastId { get; private set; }

    public Task<Paged<LogDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default)
    {
        LastQuery = query;
        return Task.FromResult(QueryResult);
    }

    public Task<ServiceResult<LogDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        LastId = id;
        return Task.FromResult(GetResult);
    }

    public Task<Guid> CreateAsync(
        string eventName,
        Guid? userId = null,
        Guid? applicationId = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        if (ThrowOnCreate) throw new InvalidOperationException("log store down");

        Events.Add(eventName);
        return Task.FromResult(Guid.NewGuid());
    }
}
