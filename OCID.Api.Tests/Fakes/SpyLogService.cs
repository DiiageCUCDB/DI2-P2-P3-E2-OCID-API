using OCID.Application.Interfaces;

namespace OCID.Api.Tests.Fakes;

/// <summary>Service de journal d'audit qui mémorise les événements écrits (et peut simuler une panne).</summary>
internal sealed class SpyLogService : ILogService
{
    public List<string> Events { get; } = [];
    public bool ThrowOnCreate { get; set; }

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
