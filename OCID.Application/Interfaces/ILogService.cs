using OCID.Application.Common;
using OCID.Domain.Dto;

namespace OCID.Application.Interfaces;

public interface ILogService
{
    /// <summary>Returns a page of logs, optionally filtered by event name.</summary>
    Task<Paged<LogDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default);

    /// <summary>Returns a log entry, or <see cref="ResultStatus.NotFound"/>.</summary>
    Task<ServiceResult<LogDto>> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Creates a single log entry and returns its id.</summary>
    Task<Guid> CreateAsync(
        string eventName,
        Guid? userId = null,
        Guid? applicationId = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}