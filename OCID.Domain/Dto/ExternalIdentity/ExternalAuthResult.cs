namespace OCID.Domain.Dto.ExternalIdentity;

public sealed record ExternalAuthResult(ExternalAuthOutcome Outcome, Guid? UserId = null, string? Email = null);