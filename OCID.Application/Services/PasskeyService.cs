using System.Security.Cryptography;
using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.Passkeys;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;

namespace OCID.Application.Services;

/// <summary>
/// Passkeys (WebAuthn / FIDO2). La vérification cryptographique est confiée à Fido2NetLib ; ce service gère les
/// challenges (à usage unique, 5 minutes), les règles métier et le stockage des clés publiques.
/// </summary>
public class PasskeyService : IPasskeyService
{
    /// <summary>Durée de vie d'un challenge : le temps de déverrouiller son appareil.</summary>
    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);

    private const string DefaultName = "Passkey";
    private const string ExpiredFlow = "The passkey request has expired or was already used. Start again.";
    private const string InvalidCredential = "The passkey response is malformed.";
    private const string RegistrationFailed = "The passkey could not be verified.";
    private const string LoginFailed = "The passkey could not be verified.";

    private readonly IFido2 _fido2;
    private readonly IPasskeyRepository _passkeys;
    private readonly IPasskeyChallengeRepository _challenges;
    private readonly IUserRepository _users;

    public PasskeyService(
        IFido2 fido2,
        IPasskeyRepository passkeys,
        IPasskeyChallengeRepository challenges,
        IUserRepository users)
    {
        _fido2 = fido2;
        _passkeys = passkeys;
        _challenges = challenges;
        _users = users;
    }

    // ---------- Enregistrement ----------

    public async Task<ServiceResult<PasskeyOptionsDto>> BeginRegistrationAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return ServiceResult<PasskeyOptionsDto>.NotFound("The current user was not found.");

        // Les clés déjà enregistrées sont exclues : l'appareil refuse de créer un doublon.
        var existing = await _passkeys.ListByUserAsync(userId, cancellationToken);

        var options = _fido2.RequestNewCredential(new RequestNewCredentialParams
        {
            User = new Fido2User
            {
                Id = userId.ToByteArray(),
                Name = user.Email,
                DisplayName = user.Email,
            },
            ExcludeCredentials = existing.Select(ToDescriptor).ToList(),
            AuthenticatorSelection = new AuthenticatorSelection
            {
                // Passkey « découvrable » : la connexion se fera sans saisir d'adresse e-mail.
                ResidentKey = ResidentKeyRequirement.Required,
                // Face ID, empreinte ou code PIN obligatoire : la passkey vaut alors deux facteurs.
                UserVerification = UserVerificationRequirement.Required,
            },
            AttestationPreference = AttestationConveyancePreference.None,
        });

        var optionsJson = options.ToJson();
        var flowId = NewFlowId();
        await _challenges.SaveAsync(
            RegistrationKey(flowId), new PasskeyChallenge(optionsJson, userId), ChallengeLifetime, cancellationToken);

        return ServiceResult<PasskeyOptionsDto>.Ok(new PasskeyOptionsDto(flowId, ToJsonElement(optionsJson)));
    }

    public async Task<ServiceResult<PasskeyDto>> CompleteRegistrationAsync(
        Guid userId,
        PasskeyRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        // Lu puis supprimé : une réponse interceptée ne peut pas être rejouée.
        var challenge = await _challenges.TakeAsync(RegistrationKey(request.FlowId), cancellationToken);
        if (challenge is null || challenge.UserId != userId)
            return ServiceResult<PasskeyDto>.Invalid(ExpiredFlow);

        var attestation = Deserialize<AuthenticatorAttestationRawResponse>(request.Credential);
        if (attestation is null)
            return ServiceResult<PasskeyDto>.Invalid(InvalidCredential);

        RegisteredPublicKeyCredential credential;
        try
        {
            credential = await _fido2.MakeNewCredentialAsync(new MakeNewCredentialParams
            {
                AttestationResponse = attestation,
                OriginalOptions = CredentialCreateOptions.FromJson(challenge.OptionsJson),
                IsCredentialIdUniqueToUserCallback = async (args, ct) =>
                    !await _passkeys.CredentialIdExistsAsync(args.CredentialId, ct),
            }, cancellationToken);
        }
        catch (Fido2VerificationException)
        {
            return ServiceResult<PasskeyDto>.Invalid(RegistrationFailed);
        }

        var passkey = new UserPasskey
        {
            UserId = userId,
            CredentialId = credential.Id,
            PublicKey = credential.PublicKey,
            SignCount = credential.SignCount,
            AaGuid = credential.AaGuid,
            Transports = credential.Transports is { Length: > 0 } transports
                ? string.Join(',', transports)
                : null,
            IsBackupEligible = credential.IsBackupEligible,
            IsBackedUp = credential.IsBackedUp,
            Name = string.IsNullOrWhiteSpace(request.Name) ? DefaultName : request.Name.Trim(),
        };

        if (!await _passkeys.AddAsync(passkey, cancellationToken))
            return ServiceResult<PasskeyDto>.Conflict("This passkey is already registered.");

        return ServiceResult<PasskeyDto>.Created(ToDto(passkey));
    }

    // ---------- Connexion ----------

    public async Task<ServiceResult<PasskeyOptionsDto>> BeginLoginAsync(CancellationToken cancellationToken = default)
    {
        // Aucune clé autorisée n'est listée : le navigateur propose les passkeys qu'il connaît pour ce site.
        var options = _fido2.GetAssertionOptions(new GetAssertionOptionsParams
        {
            AllowedCredentials = [],
            UserVerification = UserVerificationRequirement.Required,
        });

        var optionsJson = options.ToJson();
        var flowId = NewFlowId();
        await _challenges.SaveAsync(
            LoginKey(flowId), new PasskeyChallenge(optionsJson, null), ChallengeLifetime, cancellationToken);

        return ServiceResult<PasskeyOptionsDto>.Ok(new PasskeyOptionsDto(flowId, ToJsonElement(optionsJson)));
    }

    public async Task<ServiceResult<PasskeySignInResult>> CompleteLoginAsync(
        PasskeyLoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var challenge = await _challenges.TakeAsync(LoginKey(request.FlowId), cancellationToken);
        if (challenge is null)
            return ServiceResult<PasskeySignInResult>.Invalid(ExpiredFlow);

        var assertion = Deserialize<AuthenticatorAssertionRawResponse>(request.Credential);
        if (assertion?.RawId is null)
            return ServiceResult<PasskeySignInResult>.Invalid(InvalidCredential);

        var passkey = await _passkeys.GetByCredentialIdAsync(assertion.RawId, cancellationToken);
        if (passkey is null)
            return ServiceResult<PasskeySignInResult>.Invalid(LoginFailed);

        VerifyAssertionResult result;
        try
        {
            // Fido2 vérifie le challenge, l'origine, la signature avec la clé publique, Face ID / PIN
            // et refuse un compteur qui recule (signe d'une clé clonée).
            result = await _fido2.MakeAssertionAsync(new MakeAssertionParams
            {
                AssertionResponse = assertion,
                OriginalOptions = AssertionOptions.FromJson(challenge.OptionsJson),
                StoredPublicKey = passkey.PublicKey,
                StoredSignatureCounter = (uint)passkey.SignCount,
                IsUserHandleOwnerOfCredentialIdCallback = (args, _) =>
                    Task.FromResult(IsOwner(args.UserHandle, passkey.UserId)),
            }, cancellationToken);
        }
        catch (Fido2VerificationException)
        {
            return ServiceResult<PasskeySignInResult>.Invalid(LoginFailed);
        }

        await _passkeys.RecordUseAsync(
            passkey.Id, result.SignCount, result.IsBackedUp, DateTimeOffset.UtcNow, cancellationToken);

        return ServiceResult<PasskeySignInResult>.Ok(new PasskeySignInResult(passkey.UserId, passkey.User.Email));
    }

    // ---------- Gestion ----------

    public async Task<ServiceResult<IReadOnlyList<PasskeyDto>>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var passkeys = await _passkeys.ListByUserAsync(userId, cancellationToken);
        return ServiceResult<IReadOnlyList<PasskeyDto>>.Ok(passkeys.Select(ToDto).ToList());
    }

    public async Task<ServiceResult> DeleteAsync(
        Guid userId,
        Guid passkeyId,
        CancellationToken cancellationToken = default) =>
        await _passkeys.DeleteAsync(userId, passkeyId, cancellationToken)
            ? ServiceResult.Success()
            : ServiceResult.NotFound($"Passkey {passkeyId} was not found.");

    // ---------- Outils ----------

    private static string RegistrationKey(string flowId) => $"passkey:register:{flowId}";
    private static string LoginKey(string flowId) => $"passkey:login:{flowId}";

    /// <summary>Identifiant de cérémonie imprévisible (128 bits).</summary>
    private static string NewFlowId() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    private static JsonElement ToJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static T? Deserialize<T>(JsonElement json) where T : class
    {
        if (json.ValueKind != JsonValueKind.Object) return null;
        try
        {
            return json.Deserialize<T>();
        }
        catch (Exception ex) when (ex is JsonException or FormatException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Le « user handle » renvoyé par l'appareil doit désigner le propriétaire de la passkey.</summary>
    private static bool IsOwner(byte[]? userHandle, Guid userId) =>
        userHandle is { Length: 16 } && new Guid(userHandle) == userId;

    private static PublicKeyCredentialDescriptor ToDescriptor(UserPasskey passkey) =>
        new(PublicKeyCredentialType.PublicKey, passkey.CredentialId, ParseTransports(passkey.Transports));

    private static AuthenticatorTransport[]? ParseTransports(string? transports) =>
        transports is null
            ? null
            : transports.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(t => Enum.TryParse<AuthenticatorTransport>(t, out var value) ? value : (AuthenticatorTransport?)null)
                .OfType<AuthenticatorTransport>()
                .ToArray();

    private static PasskeyDto ToDto(UserPasskey passkey) => new(
        passkey.Id,
        passkey.Name,
        passkey.IsBackedUp,
        passkey.CreatedAt,
        passkey.LastUsedAt);
}
