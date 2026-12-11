using OCID.Application.Interfaces;
using OCID.Infrastructure.Interfaces;
using OCID.Application.Services.Authentication;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Auth;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;
using OCID.Infrastructure.Security;
using OtpNet;

namespace OCID.Application.Services;

/// <summary>
/// Logique de connexion avec TOTP obligatoire. Le MFA ne peut pas être désactivé :
/// aucune méthode ne remet FirstConnexion à true ni ne supprime le secret.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IAuthRepository _repository;
    private readonly SecretProtector _protector;
    private readonly MfaTokenService _mfaTokens;

    /// <summary>
    /// Constructeur pour le service d'authentificaiton
    /// </summary>
    /// <param name="repository">Dépôt pour l'authentification.</param>
    /// <param name="protector">Protector pour gérer les secrets</param>
    /// <param name="mfaTokens">Gestionnaire des tokens pour le mfa</param>
    public AuthService(IAuthRepository repository, SecretProtector protector, MfaTokenService mfaTokens)
    {
        _repository = repository;
        _protector = protector;
        _mfaTokens = mfaTokens;
    }

    public async Task<LoginResult?> LoginAsync(LoginRequest r)
    {
        var user = await _repository.FindUserByEmailAsync(r.Email);
        if (user is null || !PasswordHasher.Verify(r.Password, user.PasswordHash)) return null;
        return await StartMfaAsync(user.Id, r.ClientId);
    }

    public async Task<LoginResult?> StartMfaAsync(Guid userId, string clientId)
    {
        var app = await _repository.FindApplicationByClientIdAsync(clientId);
        if (app is null) return null;

        var mfa = await _repository.GetMfaAsync(userId, app.Id);
        if (mfa is null)
        {
            mfa = new UserApplicationMfa { UserId = userId, ApplicationId = app.Id };
            await _repository.AddMfaAsync(mfa);
        }
        return new(_mfaTokens.Create(userId, app.Id), mfa.FirstConnexion);
    }

    public async Task<string?> SetupAsync(string token)
    {
        var ctx = await _mfaTokens.ReadAsync(token);
        if (ctx is null) return null;
        var mfa = await _repository.GetMfaAsync(ctx.Value.UserId, ctx.Value.AppId);
        if (mfa is null || !mfa.FirstConnexion) return null;

        var secret = KeyGeneration.GenerateRandomKey(20);
        mfa.PendingSecretEncrypted = _protector.Encrypt(secret);
        await _repository.SaveChangesAsync();

        var email = await _repository.GetUserEmailAsync(ctx.Value.UserId);
        var appName = await _repository.GetApplicationNameAsync(ctx.Value.AppId);
        var issuer = Uri.EscapeDataString(appName);
        return $"otpauth://totp/{issuer}:{Uri.EscapeDataString(email)}" +
               $"?secret={Base32Encoding.ToString(secret)}&issuer={issuer}";
    }

    public async Task<MfaUser?> ConfirmAsync(string token, string code)
    {
        var ctx = await _mfaTokens.ReadAsync(token);
        if (ctx is null) return null;
        var mfa = await _repository.GetMfaAsync(ctx.Value.UserId, ctx.Value.AppId);
        if (mfa is null || !mfa.FirstConnexion || mfa.PendingSecretEncrypted is null) return null;

        if (!await CheckAsync(mfa, mfa.PendingSecretEncrypted, code)) return null;

        mfa.SecretEncrypted = mfa.PendingSecretEncrypted;
        mfa.PendingSecretEncrypted = null;
        mfa.FirstConnexion = false;
        mfa.ConfiguredAt = DateTime.Now;
        await _repository.SaveChangesAsync();
        return new MfaUser(ctx.Value.UserId, await _repository.GetUserEmailAsync(ctx.Value.UserId));
    }

    public async Task<MfaUser?> VerifyAsync(string token, string code)
    {
        var ctx = await _mfaTokens.ReadAsync(token);
        if (ctx is null) return null;
        var mfa = await _repository.GetMfaAsync(ctx.Value.UserId, ctx.Value.AppId);
        if (mfa is null || mfa.FirstConnexion || mfa.SecretEncrypted is null) return null;

        if (!await CheckAsync(mfa, mfa.SecretEncrypted, code)) return null;

        return new MfaUser(ctx.Value.UserId, await _repository.GetUserEmailAsync(ctx.Value.UserId));
    }

    public async Task<MfaUser?> FindMfaUserAsync(string token, bool setupOnly = false)
    {
        var ctx = await _mfaTokens.ReadAsync(token);
        if (ctx is null) return null;
        if (setupOnly)
        {
            var mfa = await _repository.GetMfaAsync(ctx.Value.UserId, ctx.Value.AppId);
            if (mfa is null || !mfa.FirstConnexion) return null;
        }
        return new MfaUser(ctx.Value.UserId, await _repository.GetUserEmailAsync(ctx.Value.UserId));
    }

    public async Task<MfaUser?> CompletePasskeySetupAsync(string token)
    {
        var ctx = await _mfaTokens.ReadAsync(token);
        if (ctx is null) return null;
        var mfa = await _repository.GetMfaAsync(ctx.Value.UserId, ctx.Value.AppId);
        if (mfa is null || !mfa.FirstConnexion) return null;

        mfa.FirstConnexion = false;
        mfa.PendingSecretEncrypted = null;
        mfa.ConfiguredAt = DateTime.Now;
        await _repository.SaveChangesAsync();
        return new MfaUser(ctx.Value.UserId, await _repository.GetUserEmailAsync(ctx.Value.UserId));
    }

    private async Task<bool> CheckAsync(UserApplicationMfa m, string encryptedSecret, string code)
    {
        if (m.LockedUntil > DateTimeOffset.UtcNow) return false;

        var totp = new Totp(_protector.Decrypt(encryptedSecret));
        var ok = totp.VerifyTotp(code, out var step, new VerificationWindow(1, 1))
                 && step > m.LastUsedTimeStep;

        if (ok) { m.FailedAttempts = 0; m.LastUsedTimeStep = step; }
        else if (++m.FailedAttempts >= 5)
        {
            m.LockedUntil = DateTimeOffset.UtcNow.AddMinutes(5);
            m.FailedAttempts = 0;
        }
        await _repository.SaveChangesAsync();
        return ok;
    }
}