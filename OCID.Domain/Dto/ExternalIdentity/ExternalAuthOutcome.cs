namespace OCID.Domain.Dto.ExternalIdentity;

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