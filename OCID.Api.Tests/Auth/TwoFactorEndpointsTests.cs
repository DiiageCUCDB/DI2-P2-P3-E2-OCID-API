using System.Security.Claims;
using System.Text.Json;
using Fido2NetLib;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OCID.Api.Controllers;
using OCID.Api.Extensions;
using OCID.Api.Tests.Fakes;
using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.Auth;
using OCID.Domain.Dto.Passkeys;

namespace OCID.Api.Tests.Auth;

public class TwoFactorEndpointsTests
{
    private const string Token = "mfa-token";
    private static readonly MfaUser User = new(Guid.Parse("018f0000-0000-7000-8000-0000000000bb"), "admin@example.com");

    private readonly FakeAuthService _auth = new();
    private readonly SpySignIn _signIn = new();
    private readonly FakePasskeys _passkeys = new();
    private static readonly JsonElement Credential = JsonDocument.Parse("{}").RootElement;

    private AuthController Controller(string? bearer = Token)
    {
        var http = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddLogging()
                .AddSingleton<IAuthenticationService>(_signIn)
                .BuildServiceProvider(),
        };
        if (bearer is not null) http.Request.Headers.Authorization = $"Bearer {bearer}";

        return new AuthController(_auth, null!, _passkeys, new ConfigurationBuilder().Build(), new SpyLogService())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            ProblemDetailsFactory = new TestProblemDetailsFactory(),
        };
    }

    [Fact]
    public async Task Login_returns_the_mfa_step()
    {
        _auth.LoginResult = new LoginResult(Token, FirstConnexion: true);

        var response = await Controller(bearer: null).Login(new LoginRequest("admin@example.com", "pw", "admin-dashboard"));

        Assert.Same(_auth.LoginResult, Assert.IsType<OkObjectResult>(response).Value);
        Assert.Null(_signIn.Principal);
    }

    [Fact]
    public async Task Login_with_bad_credentials_is_unauthorized()
    {
        var response = await Controller(bearer: null).Login(new LoginRequest("admin@example.com", "wrong", "admin-dashboard"));

        Assert.IsType<UnauthorizedResult>(response);
    }

    [Fact]
    public async Task Setup_passes_the_bearer_token_and_returns_the_uri()
    {
        _auth.SetupResult = "otpauth://totp/x";

        var response = await Controller().Setup();

        Assert.Equal(Token, _auth.LastToken);
        Assert.NotNull(Assert.IsType<OkObjectResult>(response).Value);
    }

    [Fact]
    public async Task Setup_with_an_invalid_token_is_unauthorized()
    {
        Assert.IsType<UnauthorizedResult>(await Controller().Setup());
    }

    [Fact]
    public async Task Confirm_with_the_right_code_opens_the_session()
    {
        _auth.ConfirmResult = User;

        var response = await Controller().Confirm(new CodeRequest("123456"));

        Assert.IsType<OkResult>(response);
        Assert.Equal((Token, "123456"), (_auth.LastToken, _auth.LastCode));
        AssertSessionOpenedFor(User);
    }

    [Fact]
    public async Task Confirm_with_a_wrong_code_does_not_open_a_session()
    {
        var response = await Controller().Confirm(new CodeRequest("000000"));

        Assert.IsType<UnauthorizedResult>(response);
        Assert.Null(_signIn.Principal);
    }

    [Fact]
    public async Task Verify_with_the_right_code_opens_the_session()
    {
        _auth.VerifyResult = User;

        var response = await Controller().Verify(new CodeRequest("123456"));

        Assert.IsType<OkResult>(response);
        AssertSessionOpenedFor(User);
    }

    [Fact]
    public async Task Verify_with_a_wrong_code_does_not_open_a_session()
    {
        var response = await Controller().Verify(new CodeRequest("000000"));

        Assert.IsType<UnauthorizedResult>(response);
        Assert.Null(_signIn.Principal);
    }

    // ---------- déconnexion ----------

    [Fact]
    public async Task Logout_closes_the_session_cookie()
    {
        var response = await Controller(bearer: null).Logout(CancellationToken.None);

        Assert.IsType<NoContentResult>(response);
        Assert.Equal(ExternalAuthenticationExtensions.ApplicationCookieScheme, _signIn.SignedOutScheme);
    }

    // ---------- passkey comme 2e facteur ----------

    [Fact]
    public async Task Passkey_setup_options_are_refused_once_the_mfa_is_configured()
    {
        var response = await Controller().MfaPasskeyRegisterOptions(CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(response.Result);
        Assert.True(_auth.LastSetupOnly);
        Assert.Null(_passkeys.LastUserId);
    }

    [Fact]
    public async Task Passkey_setup_options_are_made_for_the_token_user()
    {
        _auth.SetupUser = User;

        var response = await Controller().MfaPasskeyRegisterOptions(CancellationToken.None);

        Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(User.UserId, _passkeys.LastUserId);
    }

    [Fact]
    public async Task Passkey_setup_registers_the_key_finishes_the_mfa_and_opens_the_session()
    {
        _auth.SetupUser = User;
        _auth.PasskeySetupResult = User;

        var response = await Controller().MfaPasskeyRegisterVerify(new PasskeyRegistrationRequest("flow", Credential, null), CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, Assert.IsType<ObjectResult>(response.Result).StatusCode);
        Assert.Equal(User.UserId, _passkeys.LastUserId);
        AssertSessionOpenedFor(User);
    }

    [Fact]
    public async Task Passkey_setup_with_a_bad_device_answer_opens_no_session()
    {
        _auth.SetupUser = User;
        _passkeys.RegistrationResult = ServiceResult<PasskeyDto>.Invalid("The passkey could not be verified.");

        var response = await Controller().MfaPasskeyRegisterVerify(new PasskeyRegistrationRequest("flow", Credential, null), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(response.Result).StatusCode);
        Assert.Null(_signIn.Principal);
    }

    [Fact]
    public async Task Passkey_setup_without_a_valid_token_is_unauthorized()
    {
        var response = await Controller().MfaPasskeyRegisterVerify(new PasskeyRegistrationRequest("flow", Credential, null), CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(response.Result);
        Assert.Null(_signIn.Principal);
    }

    [Fact]
    public async Task Passkey_second_factor_options_need_a_valid_token()
    {
        Assert.IsType<UnauthorizedResult>((await Controller().MfaPasskeyLoginOptions(CancellationToken.None)).Result);

        _auth.TokenUser = User;
        Assert.IsType<OkObjectResult>((await Controller().MfaPasskeyLoginOptions(CancellationToken.None)).Result);
        Assert.False(_auth.LastSetupOnly);
    }

    [Fact]
    public async Task Passkey_second_factor_opens_the_session_for_the_same_user()
    {
        _auth.TokenUser = User;
        _passkeys.LoginResult = ServiceResult<PasskeySignInResult>.Ok(new PasskeySignInResult(User.UserId, User.Email));

        var response = await Controller().MfaPasskeyLoginVerify(new PasskeyLoginRequest("flow", Credential), CancellationToken.None);

        Assert.IsType<OkResult>(response);
        AssertSessionOpenedFor(User);
    }

    [Fact]
    public async Task Passkey_second_factor_refuses_a_passkey_of_another_account()
    {
        _auth.TokenUser = User;
        _passkeys.LoginResult = ServiceResult<PasskeySignInResult>.Ok(new PasskeySignInResult(Guid.NewGuid(), "other@example.com"));

        var response = await Controller().MfaPasskeyLoginVerify(new PasskeyLoginRequest("flow", Credential), CancellationToken.None);

        Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(response).StatusCode);
        Assert.Null(_signIn.Principal);
    }

    [Fact]
    public async Task Passkey_second_factor_without_a_valid_token_is_unauthorized()
    {
        var response = await Controller().MfaPasskeyLoginVerify(new PasskeyLoginRequest("flow", Credential), CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(response);
        Assert.Null(_signIn.Principal);
    }

    [Fact]
    public void Passkeys_are_configured_from_the_passkeys_section()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Passkeys:ServerDomain"] = "ocid.example",
                ["Passkeys:Origins:0"] = "https://ocid.example/",
            })
            .Build();

        var fido2 = new ServiceCollection().AddPasskeys(configuration).BuildServiceProvider().GetRequiredService<IFido2>();

        Assert.NotNull(fido2);
    }

    [Fact]
    public void Passkeys_default_to_the_frontend_origin()
    {
        var configuration = new ConfigurationBuilder().Build();

        var fido2 = new ServiceCollection().AddPasskeys(configuration).BuildServiceProvider().GetRequiredService<IFido2>();

        Assert.NotNull(fido2);
    }

    private void AssertSessionOpenedFor(MfaUser user)
    {
        Assert.Equal(ExternalAuthenticationExtensions.ApplicationCookieScheme, _signIn.Scheme);
        Assert.Equal(user.UserId.ToString(), _signIn.Principal!.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal(user.Email, _signIn.Principal.FindFirstValue(ClaimTypes.Email));
    }

    private sealed class FakeAuthService : IAuthService
    {
        public LoginResult? LoginResult { get; set; }
        public string? SetupResult { get; set; }
        public MfaUser? ConfirmResult { get; set; }
        public MfaUser? VerifyResult { get; set; }
        public string? LastToken { get; private set; }
        public string? LastCode { get; private set; }

        public Task<LoginResult?> LoginAsync(LoginRequest r) => Task.FromResult(LoginResult);

        public Task<string?> SetupAsync(string mfaToken)
        {
            LastToken = mfaToken;
            return Task.FromResult(SetupResult);
        }

        public Task<MfaUser?> ConfirmAsync(string mfaToken, string code)
        {
            (LastToken, LastCode) = (mfaToken, code);
            return Task.FromResult(ConfirmResult);
        }

        public Task<MfaUser?> VerifyAsync(string mfaToken, string code)
        {
            (LastToken, LastCode) = (mfaToken, code);
            return Task.FromResult(VerifyResult);
        }

        public Task<LoginResult?> StartMfaAsync(Guid userId, string clientId) => Task.FromResult(LoginResult);

        public MfaUser? TokenUser { get; set; }
        public MfaUser? SetupUser { get; set; }
        public MfaUser? PasskeySetupResult { get; set; }
        public bool? LastSetupOnly { get; private set; }

        public Task<MfaUser?> FindMfaUserAsync(string mfaToken, bool setupOnly = false)
        {
            (LastToken, LastSetupOnly) = (mfaToken, setupOnly);
            return Task.FromResult(setupOnly ? SetupUser : TokenUser);
        }

        public Task<MfaUser?> CompletePasskeySetupAsync(string mfaToken) => Task.FromResult(PasskeySetupResult);
    }

    private sealed class FakePasskeys : IPasskeyService
    {
        private static readonly PasskeyOptionsDto Options = new("flow", JsonDocument.Parse("{}").RootElement);

        public Guid? LastUserId { get; private set; }
        public ServiceResult<PasskeyDto> RegistrationResult { get; set; } =
            ServiceResult<PasskeyDto>.Created(new PasskeyDto(Guid.NewGuid(), "Mac", false, DateTimeOffset.UtcNow, null));
        public ServiceResult<PasskeySignInResult> LoginResult { get; set; } =
            ServiceResult<PasskeySignInResult>.Invalid("The passkey could not be verified.");

        public Task<ServiceResult<PasskeyOptionsDto>> BeginRegistrationAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            LastUserId = userId;
            return Task.FromResult(ServiceResult<PasskeyOptionsDto>.Ok(Options));
        }

        public Task<ServiceResult<PasskeyDto>> CompleteRegistrationAsync(Guid userId, PasskeyRegistrationRequest request,
            CancellationToken cancellationToken = default)
        {
            LastUserId = userId;
            return Task.FromResult(RegistrationResult);
        }

        public Task<ServiceResult<PasskeyOptionsDto>> BeginLoginAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(ServiceResult<PasskeyOptionsDto>.Ok(Options));

        public Task<ServiceResult<PasskeySignInResult>> CompleteLoginAsync(PasskeyLoginRequest request,
            CancellationToken cancellationToken = default) => Task.FromResult(LoginResult);

        public Task<ServiceResult<IReadOnlyList<PasskeyDto>>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(ServiceResult<IReadOnlyList<PasskeyDto>>.Ok([]));

        public Task<ServiceResult> DeleteAsync(Guid userId, Guid passkeyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(ServiceResult.Success());
    }

    private sealed class TestProblemDetailsFactory : ProblemDetailsFactory
    {
        public override ProblemDetails CreateProblemDetails(
            HttpContext httpContext, int? statusCode = null, string? title = null,
            string? type = null, string? detail = null, string? instance = null)
            => new() { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };

        public override ValidationProblemDetails CreateValidationProblemDetails(
            HttpContext httpContext, ModelStateDictionary modelStateDictionary,
            int? statusCode = null, string? title = null, string? type = null,
            string? detail = null, string? instance = null)
            => new(modelStateDictionary) { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };
    }

    private sealed class SpySignIn : IAuthenticationService
    {
        public string? Scheme { get; private set; }
        public ClaimsPrincipal? Principal { get; private set; }

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            (Scheme, Principal) = (scheme, principal);
            return Task.CompletedTask;
        }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public string? SignedOutScheme { get; private set; }

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            SignedOutScheme = scheme;
            return Task.CompletedTask;
        }
    }
}
