namespace OCID.Domain.Dto;

/// <summary>Log entry exposed by the API.</summary>
public sealed record LogDto(
    Guid Id,
    string Event,
    DateTimeOffset Timestamp,
    Guid? UserId,
    Guid? ApplicationId,
    string? IpAddress);