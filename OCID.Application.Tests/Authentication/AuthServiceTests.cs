using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OCID.Application.Services;
using OCID.Application.Services.Authentication;
using OCID.Domain.Dto.Auth;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Interfaces;
using OCID.Infrastructure.Security;
using OtpNet;
using AppEntity = OCID.Infrastructure.Entities.Application;

namespace OCID.Application.Tests.Authentication;

public class AuthServiceTests
{
    private const string Password = "Correct-Horse-1";
    private const string ClientId = "admin-dashboard";

    private readonly FakeAuthRepository _repository = new();
    private readonly SecretProtector _protector;
    private readonly MfaTokenService _tokens;
    private readonly AuthService _service;
    private readonly User _user;
    private readonly AppEntity _app;

    public AuthServiceTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Mfa:EncryptionKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            })
            .Build();
        _protector = new SecretProtector(configuration);
        _tokens = new MfaTokenService(Options.Create(new MfaTokenOptions { Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) }));
        _service = new AuthService(_repository, _protector, _tokens);

        _user = new User { Id = Guid.NewGuid(), Email = "admin@example.com", PasswordHash = PasswordHasher.Hash(Password) };
        _app = new AppEntity { Id = Guid.NewGuid(), Name = "Admin Dashboard", ClientId = ClientId };
        _repository.Users.Add(_user);
        _repository.Applications.Add(_app);
    }

    // ---------- login (1er facteur) ----------

    [Fact]
    public async Task Login_with_an_unknown_email_fails()
    {
        Assert.Null(await _service.LoginAsync(new LoginRequest("nobody@example.com", Password, ClientId)));
    }

    [Fact]
    public async Task Login_with_a_wrong_password_fails()
    {
        Assert.Null(await _service.LoginAsync(new LoginRequest(_user.Email, "wrong", ClientId)));
    }

    [Fact]
    public async Task Login_with_an_unknown_client_fails()
    {
        Assert.Null(await _service.LoginAsync(new LoginRequest(_user.Email, Password, "unknown")));
    }

    [Fact]
    public async Task First_login_creates_the_mfa_entry_and_asks_for_setup()
    {
        var result = await _service.LoginAsync(new LoginRequest(_user.Email, Password, ClientId));

        Assert.NotNull(result);
        Assert.True(result.FirstConnexion);
        var mfa = Assert.Single(_repository.Mfas);
        Assert.Equal((_user.Id, _app.Id), (mfa.UserId, mfa.ApplicationId));
        Assert.Equal((_user.Id, _app.Id), await _tokens.ReadAsync(result.MfaToken));
    }

    [Fact]
    public async Task Next_login_reuses_the_mfa_entry_and_asks_for_the_code()
    {
        var mfa = ConfiguredMfa(out _);

        var result = await _service.StartMfaAsync(_user.Id, ClientId);

        Assert.NotNull(result);
        Assert.False(result.FirstConnexion);
        Assert.Same(mfa, Assert.Single(_repository.Mfas));
    }

    // ---------- setup + confirm (première connexion) ----------

    [Fact]
    public async Task Setup_rejects_an_invalid_token()
    {
        Assert.Null(await _service.SetupAsync("not-a-token"));
    }

    [Fact]
    public async Task Setup_returns_an_otpauth_uri_and_keeps_the_secret_pending()
    {
        var token = await LoginTokenAsync();

        var uri = await _service.SetupAsync(token);

        Assert.NotNull(uri);
        Assert.StartsWith("otpauth://totp/Admin%20Dashboard:admin%40example.com?secret=", uri);
        var mfa = Assert.Single(_repository.Mfas);
        Assert.NotNull(mfa.PendingSecretEncrypted);
        Assert.Null(mfa.SecretEncrypted);
    }

    [Fact]
    public async Task Setup_is_refused_once_the_authenticator_is_configured()
    {
        ConfiguredMfa(out _);

        Assert.Null(await _service.SetupAsync(_tokens.Create(_user.Id, _app.Id)));
    }

    [Fact]
    public async Task Confirm_with_the_right_code_activates_the_secret_and_returns_the_user()
    {
        var token = await LoginTokenAsync();
        var secret = SecretFrom(await _service.SetupAsync(token));

        var user = await _service.ConfirmAsync(token, new Totp(secret).ComputeTotp());

        Assert.Equal(new MfaUser(_user.Id, _user.Email), user);
        var mfa = Assert.Single(_repository.Mfas);
        Assert.False(mfa.FirstConnexion);
        Assert.Null(mfa.PendingSecretEncrypted);
        Assert.Equal(secret, _protector.Decrypt(mfa.SecretEncrypted!));
    }

    [Fact]
    public async Task Confirm_with_a_wrong_code_fails_and_counts_the_attempt()
    {
        var token = await LoginTokenAsync();
        await _service.SetupAsync(token);

        Assert.Null(await _service.ConfirmAsync(token, "000000"));

        var mfa = Assert.Single(_repository.Mfas);
        Assert.True(mfa.FirstConnexion);
        Assert.Equal(1, mfa.FailedAttempts);
    }

    [Fact]
    public async Task Confirm_without_setup_fails()
    {
        var token = await LoginTokenAsync();

        Assert.Null(await _service.ConfirmAsync(token, "123456"));
    }

    // ---------- verify (connexions suivantes) ----------

    [Fact]
    public async Task Verify_with_the_right_code_returns_the_user()
    {
        ConfiguredMfa(out var secret);

        var user = await _service.VerifyAsync(_tokens.Create(_user.Id, _app.Id), new Totp(secret).ComputeTotp());

        Assert.Equal(new MfaUser(_user.Id, _user.Email), user);
    }

    [Fact]
    public async Task Verify_with_a_wrong_code_fails()
    {
        ConfiguredMfa(out var secret);
        var wrong = new Totp(secret).ComputeTotp(DateTime.UtcNow.AddHours(1));

        Assert.Null(await _service.VerifyAsync(_tokens.Create(_user.Id, _app.Id), wrong));
        Assert.Equal(1, _repository.Mfas.Single().FailedAttempts);
    }

    [Fact]
    public async Task Verify_refuses_a_code_that_was_already_used()
    {
        ConfiguredMfa(out var secret);
        var token = _tokens.Create(_user.Id, _app.Id);
        var code = new Totp(secret).ComputeTotp();

        Assert.NotNull(await _service.VerifyAsync(token, code));
        Assert.Null(await _service.VerifyAsync(token, code));
    }

    [Fact]
    public async Task Verify_locks_the_account_after_five_wrong_codes()
    {
        var mfa = ConfiguredMfa(out var secret);
        var token = _tokens.Create(_user.Id, _app.Id);

        for (var i = 0; i < 5; i++) await _service.VerifyAsync(token, "000000");

        Assert.NotNull(mfa.LockedUntil);
        Assert.Null(await _service.VerifyAsync(token, new Totp(secret).ComputeTotp()));
    }

    [Fact]
    public async Task Verify_is_refused_before_the_authenticator_is_configured()
    {
        var token = await LoginTokenAsync();

        Assert.Null(await _service.VerifyAsync(token, "123456"));
    }

    [Fact]
    public async Task Verify_rejects_an_invalid_token()
    {
        Assert.Null(await _service.VerifyAsync("not-a-token", "123456"));
    }

    // ---------- passkey comme 2e facteur ----------

    [Fact]
    public async Task FindMfaUser_returns_the_token_user()
    {
        var token = await LoginTokenAsync();

        Assert.Equal(new MfaUser(_user.Id, _user.Email), await _service.FindMfaUserAsync(token));
        Assert.Equal(new MfaUser(_user.Id, _user.Email), await _service.FindMfaUserAsync(token, setupOnly: true));
    }

    [Fact]
    public async Task FindMfaUser_for_setup_is_refused_once_the_mfa_is_configured()
    {
        ConfiguredMfa(out _);
        var token = _tokens.Create(_user.Id, _app.Id);

        Assert.Null(await _service.FindMfaUserAsync(token, setupOnly: true));
        Assert.NotNull(await _service.FindMfaUserAsync(token));
    }

    [Fact]
    public async Task FindMfaUser_rejects_an_invalid_token()
    {
        Assert.Null(await _service.FindMfaUserAsync("not-a-token"));
    }

    [Fact]
    public async Task CompletePasskeySetup_finishes_the_first_connexion()
    {
        var token = await LoginTokenAsync();
        await _service.SetupAsync(token);

        var user = await _service.CompletePasskeySetupAsync(token);

        Assert.Equal(new MfaUser(_user.Id, _user.Email), user);
        var mfa = Assert.Single(_repository.Mfas);
        Assert.False(mfa.FirstConnexion);
        Assert.Null(mfa.PendingSecretEncrypted);
        Assert.NotNull(mfa.ConfiguredAt);
        Assert.Null(await _service.CompletePasskeySetupAsync(token));
    }

    [Fact]
    public async Task CompletePasskeySetup_rejects_an_invalid_token()
    {
        Assert.Null(await _service.CompletePasskeySetupAsync("not-a-token"));
    }

    // ---------- clé du mfaToken ----------

    [Theory]
    [InlineData("")]
    [InlineData("not base64!")]
    [InlineData("c2hvcnQ=")]
    public void MfaTokenService_refuses_a_missing_invalid_or_short_key(string key)
    {
        Assert.Throws<InvalidOperationException>(() => new MfaTokenService(Options.Create(new MfaTokenOptions { Key = key })));
    }

    // ---------- helpers ----------

    private async Task<string> LoginTokenAsync() =>
        (await _service.LoginAsync(new LoginRequest(_user.Email, Password, ClientId)))!.MfaToken;

    private UserApplicationMfa ConfiguredMfa(out byte[] secret)
    {
        secret = KeyGeneration.GenerateRandomKey(20);
        var mfa = new UserApplicationMfa
        {
            UserId = _user.Id,
            ApplicationId = _app.Id,
            FirstConnexion = false,
            SecretEncrypted = _protector.Encrypt(secret),
        };
        _repository.Mfas.Add(mfa);
        return mfa;
    }

    private static byte[] SecretFrom(string? otpauthUri)
    {
        var query = new Uri(otpauthUri!).Query.TrimStart('?').Split('&');
        return Base32Encoding.ToBytes(query.Single(part => part.StartsWith("secret=", StringComparison.Ordinal))[7..]);
    }

    private sealed class FakeAuthRepository : IAuthRepository
    {
        public List<User> Users { get; } = [];
        public List<AppEntity> Applications { get; } = [];
        public List<UserApplicationMfa> Mfas { get; } = [];

        public Task<User?> FindUserByEmailAsync(string email) =>
            Task.FromResult(Users.SingleOrDefault(user => user.Email == email));

        public Task<AppEntity?> FindApplicationByClientIdAsync(string clientId) =>
            Task.FromResult(Applications.SingleOrDefault(app => app.ClientId == clientId));

        public Task<UserApplicationMfa?> GetMfaAsync(Guid userId, Guid appId) =>
            Task.FromResult(Mfas.SingleOrDefault(mfa => mfa.UserId == userId && mfa.ApplicationId == appId));

        public Task AddMfaAsync(UserApplicationMfa mfa)
        {
            Mfas.Add(mfa);
            return Task.CompletedTask;
        }

        public Task<string> GetUserEmailAsync(Guid userId) => Task.FromResult(Users.Single(user => user.Id == userId).Email);

        public Task<string> GetApplicationNameAsync(Guid appId) =>
            Task.FromResult(Applications.Single(app => app.Id == appId).Name);

        public Task SaveChangesAsync() => Task.CompletedTask;
    }
}
