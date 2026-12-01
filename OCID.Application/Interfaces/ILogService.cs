namespace OCID.Application.Interfaces;

public interface ILogService
{
    /// <summary>Creates a single log entry and returns its id.</summary>
    Task<Guid> CreateAsync(
        string eventName,
        Guid? userId = null,
        Guid? applicationId = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}