using OCID.Domain.Dto.Passkeys;

namespace OCID.Infrastructure.Interfaces;

/// <summary>Stockage temporaire des challenges WebAuthn, à usage unique.</summary>
public interface IPasskeyChallengeRepository
{
    /// <summary>Garde une cérémonie en cours pendant la durée indiquée.</summary>
    Task SaveAsync(string key, PasskeyChallenge challenge, TimeSpan lifetime, CancellationToken cancellationToken = default);

    /// <summary>Relit une cérémonie et la supprime en même temps : un challenge ne sert qu'une fois.</summary>
    Task<PasskeyChallenge?> TakeAsync(string key, CancellationToken cancellationToken = default);
}
