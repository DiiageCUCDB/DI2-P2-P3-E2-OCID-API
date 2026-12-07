namespace OCID.Domain.Dto.Auth;

public enum ExternalAuthOutcome
{
    Succeeded,
    InvalidProfile,
    ExistingAccount,
    AlreadyLinked,
    ProviderAlreadyLinked,
    NotFound,
    LastSignInMethod,
}

public sealed record ExternalProviderProfile(
    string Provider,
    string Subject,
    string? Email,
    string? DisplayName,
    string? AccessToken,
    string? RefreshToken,
    DateTimeOffset? AccessTokenExpiresAt,
    string? GrantedScopes);

public sealed record ExternalIdentityAccount(Guid UserId, string Email);

public sealed record ExternalAuthResult(ExternalAuthOutcome Outcome, Guid? UserId = null, string? Email = null);

public sealed record ExternalConnectionDto(
    string Provider,
    string? Email,
    string? DisplayName,
    DateTimeOffset LinkedAt,
    DateTimeOffset? AccessTokenExpiresAt);