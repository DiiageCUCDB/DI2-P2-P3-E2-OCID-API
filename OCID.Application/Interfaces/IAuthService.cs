using OCID.Domain.Dto;
using OCID.Domain.Dto.Auth;

namespace OCID.Application.Interfaces;

/// <summary>
/// Connexion en deux étapes : mot de passe, puis code TOTP.
/// </summary>
public interface IAuthService
{
    ///
    /// Login
    ///


    /// Register
    ///


    ///
    /// me
    ///


    ///
    /// refresh
    ///


    ///
    /// 2mfa
    ///

    /// <summary>
    /// Vérifie email et mot de passe, crée la ligne MFA si elle n'existe pas,
    /// puis renvoie un mfaToken. Renvoie null si les identifiants ou l'application sont invalides.
    /// </summary>
    Task<LoginResult?> LoginAsync(LoginRequest r);

    /// <summary>
    /// Première connexion seulement. Génère un secret en attente et renvoie l'URI <c>otpauth://</c> à mettre en QR code.
    /// Renvoie null si le token est invalide ou si le MFA est déjà configuré.
    /// </summary>
    Task<string?> SetupAsync(string mfaToken);

    /// <summary>
    /// Première connexion. Vérifie le premier code, active le secret et passe FirstConnexion à false.
    /// </summary>
    Task<MfaUser?> ConfirmAsync(string mfaToken, string code);

    /// <summary>
    /// Connexions suivantes. Vérifie le code contre le secret définitif.
    /// </summary>
    Task<MfaUser?> VerifyAsync(string mfaToken, string code);

    /// <summary>
    /// Démarre le MFA dans le callback
    /// </summary>
    /// <param name="userId">L'utilisateur qui veut se connecter</param>
    /// <param name="clientId">L'application qui permet de se connecter</param>
    /// <returns>Si la connexion a réussi</returns>
    Task<LoginResult?> StartMfaAsync(Guid userId, string clientId);

    /// <summary>
    /// Utilisateur du mfaToken, pour le 2e facteur par passkey. Avec <paramref name="setupOnly"/>,
    /// seulement à la première connexion (aucun 2e facteur configuré) : sinon, le mot de passe seul
    /// suffirait à ajouter une passkey et à contourner le TOTP.
    /// </summary>
    Task<MfaUser?> FindMfaUserAsync(string mfaToken, bool setupOnly = false);

    /// <summary>
    /// Première connexion terminée avec une passkey (au lieu du TOTP) : passe FirstConnexion à false.
    /// Renvoie null si le token est invalide ou si le MFA est déjà configuré.
    /// </summary>
    Task<MfaUser?> CompletePasskeySetupAsync(string mfaToken);

    ///
    /// passkey
    ///

    ///
    /// connecteur
    ///
}