using OCID.Application.Common;
using OCID.Domain.Dto.Passkeys;

namespace OCID.Application.Interfaces;

/// <summary>
/// Enregistrement et connexion par passkey (WebAuthn / FIDO2). Chaque cérémonie se fait en deux temps :
/// le serveur envoie un challenge (« options »), puis vérifie la réponse signée par l'appareil (« verify »).
/// </summary>
public interface IPasskeyService
{
    /// <summary>Démarre l'ajout d'une passkey au compte de l'utilisateur connecté.</summary>
    Task<ServiceResult<PasskeyOptionsDto>> BeginRegistrationAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Vérifie la réponse de l'appareil et enregistre la clé publique.</summary>
    Task<ServiceResult<PasskeyDto>> CompleteRegistrationAsync(
        Guid userId,
        PasskeyRegistrationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Démarre une connexion : le navigateur proposera lui-même les passkeys disponibles.</summary>
    Task<ServiceResult<PasskeyOptionsDto>> BeginLoginAsync(CancellationToken cancellationToken = default);

    /// <summary>Vérifie la signature de l'appareil et renvoie l'utilisateur à connecter.</summary>
    Task<ServiceResult<PasskeySignInResult>> CompleteLoginAsync(
        PasskeyLoginRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Passkeys de l'utilisateur.</summary>
    Task<ServiceResult<IReadOnlyList<PasskeyDto>>> ListAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Retire une passkey du compte de l'utilisateur.</summary>
    Task<ServiceResult> DeleteAsync(Guid userId, Guid passkeyId, CancellationToken cancellationToken = default);
}
