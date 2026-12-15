using System.Security.Claims;
using System.Text.Json;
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
using OCID.Domain.Dto.Passkeys;

namespace OCID.Api.Tests.Auth;

public class PasskeyEndpointsTests
{
    private static readonly Guid UserId = Guid.Parse("018f0000-0000-7000-8000-0000000000aa");
    private static readonly JsonElement Credential = JsonDocument.Parse("{}").RootElement;

    private readonly FakePasskeyService _passkeys = new();
    private readonly SpyLogService _log = new();
    private readonly SpyAuthenticationService _authentication = new();

    private ControllerContext Context(Guid? userId = null)
    {
        var user = userId is { } id
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "test"))
            : new ClaimsPrincipal(new ClaimsIdentity());

        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = user,
                RequestServices = new ServiceCollection()
                    .AddLogging()
                    .AddSingleton<IAuthenticationService>(_authentication)
                    .BuildServiceProvider(),
            },
        };
    }

    private AuthController Auth(Guid? userId = null) =>
        new(null!, null!, _passkeys, new ConfigurationBuilder().Build(), _log)
        {
            ControllerContext = Context(userId),
            ProblemDetailsFactory = new TestProblemDetailsFactory(),
        };

    private AccountController Account(Guid? userId = null) =>
        new(null!, _passkeys, _log)
        {
            ControllerContext = Context(userId),
            ProblemDetailsFactory = new TestProblemDetailsFactory(),
        };

    // ---------- enregistrement ----------

    [Fact]
    public async Task RegisterOptions_requires_a_signed_in_user()
    {
        var response = await Auth().PasskeyRegisterOptions(CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(response.Result);
        Assert.Null(_passkeys.LastUserId);
    }

    [Fact]
    public async Task RegisterOptions_returns_the_options_for_the_current_user_without_caching()
    {
        var controller = Auth(UserId);

        var response = await controller.PasskeyRegisterOptions(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal("flow", Assert.IsType<PasskeyOptionsDto>(ok.Value).FlowId);
        Assert.Equal(UserId, _passkeys.LastUserId);
        Assert.Equal("no-store", controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task RegisterVerify_returns_201_and_writes_an_audit_log()
    {
        var response = await Auth(UserId).PasskeyRegisterVerify(
            new PasskeyRegistrationRequest("flow", Credential, "Mac"), CancellationToken.None);

        var created = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Contains("passkey.registered", _log.Events);
    }

    [Fact]
    public async Task RegisterVerify_returns_400_when_the_passkey_is_rejected()
    {
        _passkeys.RegistrationResult = ServiceResult<PasskeyDto>.Invalid("The passkey could not be verified.");

        var response = await Auth(UserId).PasskeyRegisterVerify(
            new PasskeyRegistrationRequest("flow", Credential, null), CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.DoesNotContain("passkey.registered", _log.Events);
    }

    // ---------- connexion ----------

    [Fact]
    public async Task LoginOptions_is_open_to_anonymous_users()
    {
        var response = await Auth().PasskeyLoginOptions(CancellationToken.None);

        Assert.IsType<OkObjectResult>(response.Result);
    }

    [Fact]
    public async Task LoginVerify_opens_the_session_cookie_for_the_recognised_user()
    {
        var response = await Auth().PasskeyLoginVerify(new PasskeyLoginRequest("flow", Credential), CancellationToken.None);

        Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(ExternalAuthenticationExtensions.ApplicationCookieScheme, _authentication.Scheme);
        Assert.Equal(UserId.ToString(), _authentication.Principal!.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal("issam@example.com", _authentication.Principal.FindFirstValue(ClaimTypes.Email));
        Assert.Contains("passkey.signed_in", _log.Events);
    }

    [Fact]
    public async Task LoginVerify_returns_401_without_opening_a_session_when_verification_fails()
    {
        _passkeys.LoginResult = ServiceResult<PasskeySignInResult>.Invalid("The passkey could not be verified.");

        var response = await Auth().PasskeyLoginVerify(new PasskeyLoginRequest("flow", Credential), CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
        Assert.Null(_authentication.Principal);
        Assert.Contains("passkey.sign_in_failed", _log.Events);
    }

    // ---------- gestion ----------

    [Fact]
    public async Task GetPasskeys_requires_a_signed_in_user()
    {
        var response = await Account().GetPasskeys(CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(response.Result);
    }

    [Fact]
    public async Task GetPasskeys_lists_the_current_users_passkeys()
    {
        var response = await Account(UserId).GetPasskeys(CancellationToken.None);

        Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(UserId, _passkeys.LastUserId);
    }

    [Fact]
    public async Task DeletePasskey_returns_204_and_writes_an_audit_log()
    {
        var response = await Account(UserId).DeletePasskey(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NoContentResult>(response);
        Assert.Contains("passkey.removed", _log.Events);
    }

    [Fact]
    public async Task DeletePasskey_returns_404_for_an_unknown_passkey()
    {
        _passkeys.DeleteResult = ServiceResult.NotFound("Passkey not found.");

        var response = await Account(UserId).DeletePasskey(Guid.NewGuid(), CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(response);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.DoesNotContain("passkey.removed", _log.Events);
    }

    // ---------- doubles ----------

    private sealed class FakePasskeyService : IPasskeyService
    {
        private static readonly PasskeyOptionsDto Options = new("flow", JsonDocument.Parse("{}").RootElement);

        public Guid? LastUserId { get; private set; }

        public ServiceResult<PasskeyDto> RegistrationResult { get; set; } =
            ServiceResult<PasskeyDto>.Created(new PasskeyDto(Guid.NewGuid(), "Mac", false, DateTimeOffset.UtcNow, null));

        public ServiceResult<PasskeySignInResult> LoginResult { get; set; } =
            ServiceResult<PasskeySignInResult>.Ok(new PasskeySignInResult(UserId, "issam@example.com"));

        public ServiceResult DeleteResult { get; set; } = ServiceResult.Success();

        public Task<ServiceResult<PasskeyOptionsDto>> BeginRegistrationAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            LastUserId = userId;
            return Task.FromResult(ServiceResult<PasskeyOptionsDto>.Ok(Options));
        }

        public Task<ServiceResult<PasskeyDto>> CompleteRegistrationAsync(Guid userId, PasskeyRegistrationRequest request,
            CancellationToken cancellationToken = default) => Task.FromResult(RegistrationResult);

        public Task<ServiceResult<PasskeyOptionsDto>> BeginLoginAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(ServiceResult<PasskeyOptionsDto>.Ok(Options));

        public Task<ServiceResult<PasskeySignInResult>> CompleteLoginAsync(PasskeyLoginRequest request,
            CancellationToken cancellationToken = default) => Task.FromResult(LoginResult);

        public Task<ServiceResult<IReadOnlyList<PasskeyDto>>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            LastUserId = userId;
            return Task.FromResult(ServiceResult<IReadOnlyList<PasskeyDto>>.Ok([]));
        }

        public Task<ServiceResult> DeleteAsync(Guid userId, Guid passkeyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(DeleteResult);
    }

    /// <summary>Retient la session ouverte par SignInAsync au lieu d'écrire un vrai cookie.</summary>
    private sealed class SpyAuthenticationService : IAuthenticationService
    {
        public string? Scheme { get; private set; }
        public ClaimsPrincipal? Principal { get; private set; }

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            Scheme = scheme;
            Principal = principal;
            return Task.CompletedTask;
        }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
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
}
