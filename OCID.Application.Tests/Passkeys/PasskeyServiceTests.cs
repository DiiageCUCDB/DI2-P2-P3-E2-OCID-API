using System.Text.Json;
using Fido2NetLib.Objects;
using OCID.Application.Common;
using OCID.Application.Services;
using OCID.Domain.Dto.Passkeys;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Tests.FakeRepository;

namespace OCID.Application.Tests.Passkeys;

public class PasskeyServiceTests
{
    private static readonly byte[] CredentialId = [1, 2, 3, 4];

    private readonly FakeFido2 _fido2 = new();
    private readonly FakePasskeyRepository _passkeys = new();
    private readonly FakePasskeyChallengeRepository _challenges = new();
    private readonly FakeUserRepository _users = new();
    private readonly PasskeyService _service;
    private readonly User _user = new() { Email = "issam@example.com", PasswordHash = string.Empty };

    public PasskeyServiceTests()
    {
        _users.Users.Add(_user);
        _service = new PasskeyService(_fido2, _passkeys, _challenges, _users);
    }

    // ---------- helpers ----------

    /// <summary>Réponse du navigateur à navigator.credentials.create(), au format JSON WebAuthn.</summary>
    private static JsonElement AttestationJson() => JsonDocument.Parse("""
        {
          "id": "AQIDBA",
          "rawId": "AQIDBA",
          "type": "public-key",
          "response": { "attestationObject": "AQID", "clientDataJSON": "AQID" },
          "clientExtensionResults": {}
        }
        """).RootElement;

    /// <summary>Réponse du navigateur à navigator.credentials.get(), au format JSON WebAuthn.</summary>
    private static JsonElement AssertionJson(string rawId = "AQIDBA") => JsonDocument.Parse($$"""
        {
          "id": "{{rawId}}",
          "rawId": "{{rawId}}",
          "type": "public-key",
          "response": { "authenticatorData": "AQID", "clientDataJSON": "AQID", "signature": "AQID" },
          "clientExtensionResults": {}
        }
        """).RootElement;

    private static RegisteredPublicKeyCredential Credential(byte[]? id = null) => new()
    {
        Id = id ?? CredentialId,
        PublicKey = [7, 7, 7],
        SignCount = 0,
        AaGuid = Guid.NewGuid(),
        Transports = [AuthenticatorTransport.Internal, AuthenticatorTransport.Hybrid],
        IsBackupEligible = true,
        IsBackedUp = true,
    };

    private UserPasskey SeedPasskey(Guid? userId = null, long signCount = 5)
    {
        var owner = userId ?? _user.Id;
        var passkey = new UserPasskey
        {
            UserId = owner,
            CredentialId = CredentialId,
            PublicKey = [7, 7, 7],
            SignCount = signCount,
            Name = "MacBook",
            User = owner == _user.Id ? _user : new User { Id = owner, Email = "other@example.com" },
        };
        _passkeys.Passkeys.Add(passkey);
        return passkey;
    }

    private async Task<string> BeginRegistrationAsync()
    {
        var result = await _service.BeginRegistrationAsync(_user.Id);
        Assert.True(result.IsSuccess);
        return result.Value!.FlowId;
    }

    private async Task<string> BeginLoginAsync()
    {
        var result = await _service.BeginLoginAsync();
        Assert.True(result.IsSuccess);
        return result.Value!.FlowId;
    }

    // ---------- enregistrement : options ----------

    [Fact]
    public async Task BeginRegistrationAsync_returns_not_found_for_an_unknown_user()
    {
        var result = await _service.BeginRegistrationAsync(Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Empty(_challenges.Stored);
    }

    [Fact]
    public async Task BeginRegistrationAsync_stores_a_five_minute_challenge_for_the_user()
    {
        var result = await _service.BeginRegistrationAsync(_user.Id);

        Assert.True(result.IsSuccess);
        var (challenge, lifetime) = Assert.Single(_challenges.Stored).Value;
        Assert.Equal(_user.Id, challenge.UserId);
        Assert.Equal(TimeSpan.FromMinutes(5), lifetime);
        Assert.Equal(PasskeyService.ChallengeLifetime, lifetime);
        Assert.False(string.IsNullOrEmpty(result.Value!.Options.GetProperty("challenge").GetString()));
        Assert.Equal("issam@example.com", result.Value.Options.GetProperty("user").GetProperty("name").GetString());
    }

    [Fact]
    public async Task BeginRegistrationAsync_requires_a_discoverable_passkey_and_user_verification()
    {
        var result = await _service.BeginRegistrationAsync(_user.Id);

        var selection = result.Value!.Options.GetProperty("authenticatorSelection");
        Assert.Equal("required", selection.GetProperty("residentKey").GetString());
        Assert.Equal("required", selection.GetProperty("userVerification").GetString());
    }

    [Fact]
    public async Task BeginRegistrationAsync_excludes_the_users_existing_passkeys()
    {
        SeedPasskey();

        var result = await _service.BeginRegistrationAsync(_user.Id);

        var excluded = result.Value!.Options.GetProperty("excludeCredentials");
        Assert.Equal(1, excluded.GetArrayLength());
    }

    [Fact]
    public async Task Each_ceremony_gets_its_own_flow_id_and_challenge()
    {
        var first = await _service.BeginRegistrationAsync(_user.Id);
        var second = await _service.BeginRegistrationAsync(_user.Id);

        Assert.NotEqual(first.Value!.FlowId, second.Value!.FlowId);
        Assert.NotEqual(
            first.Value.Options.GetProperty("challenge").GetString(),
            second.Value.Options.GetProperty("challenge").GetString());
    }

    // ---------- enregistrement : vérification ----------

    [Fact]
    public async Task CompleteRegistrationAsync_saves_the_public_key_and_returns_created()
    {
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = Credential();

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), "  MacBook d'Issam  "));

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Equal("MacBook d'Issam", result.Value!.Name);
        var saved = Assert.Single(_passkeys.Passkeys);
        Assert.Equal(_user.Id, saved.UserId);
        Assert.Equal(CredentialId, saved.CredentialId);
        Assert.Equal(new byte[] { 7, 7, 7 }, saved.PublicKey);
        Assert.Equal("Internal,Hybrid", saved.Transports);
        Assert.True(saved.IsBackupEligible);
        Assert.True(saved.IsBackedUp);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_uses_a_default_name_when_none_is_given()
    {
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = Credential();

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), "   "));

        Assert.Equal("Passkey", result.Value!.Name);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_passes_the_original_challenge_to_fido2()
    {
        var options = await _service.BeginRegistrationAsync(_user.Id);
        _fido2.NextCredential = Credential();

        await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(options.Value!.FlowId, AttestationJson(), null));

        Assert.Equal(
            options.Value.Options.GetProperty("challenge").GetString(),
            Base64Url(_fido2.LastRegistration!.OriginalOptions.Challenge));
    }

    [Fact]
    public async Task CompleteRegistrationAsync_consumes_the_challenge_so_a_replay_fails()
    {
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = Credential();
        await _service.CompleteRegistrationAsync(_user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), null));

        _fido2.NextCredential = Credential([9, 9]);
        var replay = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), null));

        Assert.Equal(ResultStatus.Invalid, replay.Status);
        Assert.Single(_passkeys.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_rejects_an_unknown_or_expired_flow()
    {
        _fido2.NextCredential = Credential();

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest("unknown", AttestationJson(), null));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Null(_fido2.LastRegistration);
        Assert.Empty(_passkeys.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_rejects_a_flow_started_by_another_user()
    {
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = Credential();

        var result = await _service.CompleteRegistrationAsync(
            Guid.NewGuid(), new PasskeyRegistrationRequest(flowId, AttestationJson(), null));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Empty(_passkeys.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_rejects_a_login_flow()
    {
        var flowId = await BeginLoginAsync();
        _fido2.NextCredential = Credential();

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), null));

        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_rejects_a_malformed_credential()
    {
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = Credential();

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, JsonDocument.Parse("\"oops\"").RootElement, null));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Empty(_passkeys.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_rejects_a_response_fido2_cannot_verify()
    {
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = null;

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), null));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Empty(_passkeys.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_rejects_a_credential_already_registered()
    {
        SeedPasskey(Guid.NewGuid());
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = Credential();

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), null));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Single(_passkeys.Passkeys);
    }

    [Fact]
    public async Task CompleteRegistrationAsync_returns_conflict_when_a_concurrent_save_wins()
    {
        var flowId = await BeginRegistrationAsync();
        _fido2.NextCredential = Credential();
        _passkeys.RejectNextAdd = true;

        var result = await _service.CompleteRegistrationAsync(
            _user.Id, new PasskeyRegistrationRequest(flowId, AttestationJson(), null));

        Assert.Equal(ResultStatus.Conflict, result.Status);
    }

    // ---------- connexion ----------

    [Fact]
    public async Task BeginLoginAsync_stores_an_anonymous_challenge_without_listing_credentials()
    {
        var result = await _service.BeginLoginAsync();

        Assert.True(result.IsSuccess);
        var (challenge, lifetime) = Assert.Single(_challenges.Stored).Value;
        Assert.Null(challenge.UserId);
        Assert.Equal(TimeSpan.FromMinutes(5), lifetime);
        Assert.Equal("required", result.Value!.Options.GetProperty("userVerification").GetString());
        Assert.True(
            !result.Value.Options.TryGetProperty("allowCredentials", out var allowed)
            || allowed.GetArrayLength() == 0);
    }

    [Fact]
    public async Task CompleteLoginAsync_returns_the_user_and_records_the_new_counter()
    {
        var passkey = SeedPasskey(signCount: 5);
        var flowId = await BeginLoginAsync();
        _fido2.UserHandle = _user.Id.ToByteArray();
        _fido2.NextAssertion = new VerifyAssertionResult { CredentialId = CredentialId, SignCount = 6, IsBackedUp = true };

        var result = await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        Assert.True(result.IsSuccess);
        Assert.Equal(new PasskeySignInResult(_user.Id, "issam@example.com"), result.Value);
        Assert.Equal(6, passkey.SignCount);
        Assert.True(passkey.IsBackedUp);
        Assert.NotNull(passkey.LastUsedAt);
    }

    [Fact]
    public async Task CompleteLoginAsync_gives_fido2_the_stored_public_key_and_counter()
    {
        SeedPasskey(signCount: 5);
        var flowId = await BeginLoginAsync();
        _fido2.UserHandle = _user.Id.ToByteArray();
        _fido2.NextAssertion = new VerifyAssertionResult { CredentialId = CredentialId, SignCount = 6 };

        await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        Assert.Equal(new byte[] { 7, 7, 7 }, _fido2.LastAssertion!.StoredPublicKey);
        Assert.Equal(5u, _fido2.LastAssertion.StoredSignatureCounter);
    }

    [Fact]
    public async Task CompleteLoginAsync_consumes_the_challenge_so_a_replay_fails()
    {
        SeedPasskey();
        var flowId = await BeginLoginAsync();
        _fido2.UserHandle = _user.Id.ToByteArray();
        _fido2.NextAssertion = new VerifyAssertionResult { CredentialId = CredentialId, SignCount = 6 };
        await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        var replay = await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        Assert.Equal(ResultStatus.Invalid, replay.Status);
    }

    [Fact]
    public async Task CompleteLoginAsync_rejects_an_unknown_flow()
    {
        SeedPasskey();

        var result = await _service.CompleteLoginAsync(new PasskeyLoginRequest("unknown", AssertionJson()));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Null(_fido2.LastAssertion);
    }

    [Fact]
    public async Task CompleteLoginAsync_rejects_a_registration_flow()
    {
        SeedPasskey();
        var flowId = await BeginRegistrationAsync();

        var result = await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task CompleteLoginAsync_rejects_an_unknown_passkey()
    {
        var flowId = await BeginLoginAsync();

        var result = await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Null(_fido2.LastAssertion);
    }

    [Fact]
    public async Task CompleteLoginAsync_rejects_a_malformed_credential()
    {
        var flowId = await BeginLoginAsync();

        var result = await _service.CompleteLoginAsync(
            new PasskeyLoginRequest(flowId, JsonDocument.Parse("{}").RootElement));

        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task CompleteLoginAsync_rejects_a_signature_fido2_cannot_verify_and_keeps_the_counter()
    {
        var passkey = SeedPasskey(signCount: 5);
        var flowId = await BeginLoginAsync();
        _fido2.NextAssertion = null;

        var result = await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal(5, passkey.SignCount);
        Assert.Null(passkey.LastUsedAt);
    }

    [Fact]
    public async Task CompleteLoginAsync_rejects_a_user_handle_that_does_not_own_the_passkey()
    {
        SeedPasskey();
        var flowId = await BeginLoginAsync();
        _fido2.UserHandle = Guid.NewGuid().ToByteArray();
        _fido2.NextAssertion = new VerifyAssertionResult { CredentialId = CredentialId, SignCount = 6 };

        var result = await _service.CompleteLoginAsync(new PasskeyLoginRequest(flowId, AssertionJson()));

        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    // ---------- gestion ----------

    [Fact]
    public async Task ListAsync_returns_the_users_passkeys_without_key_material()
    {
        var passkey = SeedPasskey();

        var result = await _service.ListAsync(_user.Id);

        var dto = Assert.Single(result.Value!);
        Assert.Equal(new PasskeyDto(passkey.Id, "MacBook", false, passkey.CreatedAt, null), dto);
    }

    [Fact]
    public async Task DeleteAsync_removes_the_users_passkey()
    {
        var passkey = SeedPasskey();

        var result = await _service.DeleteAsync(_user.Id, passkey.Id);

        Assert.True(result.IsSuccess);
        Assert.Empty(_passkeys.Passkeys);
    }

    [Fact]
    public async Task DeleteAsync_returns_not_found_for_another_users_passkey()
    {
        var passkey = SeedPasskey(Guid.NewGuid());

        var result = await _service.DeleteAsync(_user.Id, passkey.Id);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Single(_passkeys.Passkeys);
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
