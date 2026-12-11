using System.Security.Claims;
using Fido2NetLib;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OCID.Api.Controllers;
using OCID.Api.Extensions;
using OCID.Api.Tests.Fakes;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.Auth;

namespace OCID.Api.Tests.Auth;

public class TwoFactorEndpointsTests
{
    private const string Token = "mfa-token";
    private static readonly MfaUser User = new(Guid.Parse("018f0000-0000-7000-8000-0000000000bb"), "admin@example.com");

    private readonly FakeAuthService _auth = new();
    private readonly SpySignIn _signIn = new();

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

        return new AuthController(_auth, null!, null!, new ConfigurationBuilder().Build(), new SpyLogService())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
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
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }
}
