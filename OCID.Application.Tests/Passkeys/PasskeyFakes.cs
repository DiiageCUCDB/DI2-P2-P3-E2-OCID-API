using Fido2NetLib;
using Fido2NetLib.Objects;
using OCID.Domain.Dto.Passkeys;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Tests.Passkeys;

/// <summary>
/// Fido2 de test : les options viennent de la vraie librairie (aucune crypto), la vérification est simulée.
/// Comme la vraie, elle appelle les callbacks d'unicité et de propriétaire, et lève Fido2VerificationException.
/// </summary>
internal sealed class FakeFido2 : IFido2
{
    private readonly Fido2 _real = new(new Fido2Configuration
    {
        ServerDomain = "localhost",
        ServerName = "OCID",
        Origins = new HashSet<string> { "http://localhost:5173" },
    });

    public RegisteredPublicKeyCredential? NextCredential { get; set; }
    public VerifyAssertionResult? NextAssertion { get; set; }
    public byte[]? UserHandle { get; set; }

    public MakeNewCredentialParams? LastRegistration { get; private set; }
    public MakeAssertionParams? LastAssertion { get; private set; }

    public CredentialCreateOptions RequestNewCredential(RequestNewCredentialParams requestNewCredentialParams) =>
        _real.RequestNewCredential(requestNewCredentialParams);

    public AssertionOptions GetAssertionOptions(GetAssertionOptionsParams getAssertionOptionsParams) =>
        _real.GetAssertionOptions(getAssertionOptionsParams);

    public async Task<RegisteredPublicKeyCredential> MakeNewCredentialAsync(
        MakeNewCredentialParams makeNewCredentialParams,
        CancellationToken cancellationToken = default)
    {
        LastRegistration = makeNewCredentialParams;
        if (NextCredential is null) throw new Fido2VerificationException("Invalid attestation.");

        var unique = await makeNewCredentialParams.IsCredentialIdUniqueToUserCallback(
            new IsCredentialIdUniqueToUserParams(NextCredential.Id, makeNewCredentialParams.OriginalOptions.User),
            cancellationToken);
        if (!unique) throw new Fido2VerificationException("Credential already registered.");

        return NextCredential;
    }

    public async Task<VerifyAssertionResult> MakeAssertionAsync(
        MakeAssertionParams makeAssertionParams,
        CancellationToken cancellationToken = default)
    {
        LastAssertion = makeAssertionParams;
        if (NextAssertion is null) throw new Fido2VerificationException("Invalid signature.");

        var owner = await makeAssertionParams.IsUserHandleOwnerOfCredentialIdCallback(
            new IsUserHandleOwnerOfCredentialIdParams(makeAssertionParams.AssertionResponse.RawId, UserHandle!),
            cancellationToken);
        if (!owner) throw new Fido2VerificationException("User handle mismatch.");

        return NextAssertion;
    }
}

internal sealed class FakePasskeyRepository : IPasskeyRepository
{
    public List<UserPasskey> Passkeys { get; } = [];

    /// <summary>Simule un doublon détecté par l'index unique au moment de l'insertion.</summary>
    public bool RejectNextAdd { get; set; }

    public Task<IReadOnlyList<UserPasskey>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<UserPasskey>>(Passkeys.Where(p => p.UserId == userId).ToList());

    public Task<UserPasskey?> GetByCredentialIdAsync(byte[] credentialId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Passkeys.FirstOrDefault(p => p.CredentialId.SequenceEqual(credentialId)));

    public Task<bool> CredentialIdExistsAsync(byte[] credentialId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Passkeys.Any(p => p.CredentialId.SequenceEqual(credentialId)));

    public Task<bool> AddAsync(UserPasskey passkey, CancellationToken cancellationToken = default)
    {
        if (RejectNextAdd) return Task.FromResult(false);
        Passkeys.Add(passkey);
        return Task.FromResult(true);
    }

    public Task RecordUseAsync(Guid passkeyId, long signCount, bool isBackedUp, DateTimeOffset usedAt,
        CancellationToken cancellationToken = default)
    {
        var passkey = Passkeys.Single(p => p.Id == passkeyId);
        passkey.SignCount = signCount;
        passkey.IsBackedUp = isBackedUp;
        passkey.LastUsedAt = usedAt;
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid userId, Guid passkeyId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Passkeys.RemoveAll(p => p.Id == passkeyId && p.UserId == userId) > 0);
}

/// <summary>Redis de test : TakeAsync supprime la valeur, comme GETDEL.</summary>
internal sealed class FakePasskeyChallengeRepository : IPasskeyChallengeRepository
{
    public Dictionary<string, (PasskeyChallenge Challenge, TimeSpan Lifetime)> Stored { get; } = [];

    public Task SaveAsync(string key, PasskeyChallenge challenge, TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        Stored[key] = (challenge, lifetime);
        return Task.CompletedTask;
    }

    public Task<PasskeyChallenge?> TakeAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(Stored.Remove(key, out var entry) ? entry.Challenge : null);
}
