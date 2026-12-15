using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace OCID.Api.Extensions;

public static class ExternalAuthenticationExtensions
{
    public const string ApplicationCookieScheme = "ocid-cookie";
    public const string ExternalCookieScheme = "ocid-external-cookie";

    public static string FrontendUrl(IConfiguration configuration)
    {
        var url = configuration["Auth:FrontendUrl"];
        return string.IsNullOrWhiteSpace(url) ? "http://localhost:5173" : url.TrimEnd('/');
    }

    public static IServiceCollection AddExternalAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var dataProtection = services.AddDataProtection().SetApplicationName("OCID");
        var keyPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keyPath))
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
        var cookieSecurePolicy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = ApplicationCookieScheme;
                options.DefaultSignInScheme = ApplicationCookieScheme;
                options.DefaultChallengeScheme = ApplicationCookieScheme;
            })
            .AddCookie(ApplicationCookieScheme, options =>
            {
                options.Cookie.Name = "OCID.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = cookieSecurePolicy;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            })
            .AddCookie(ExternalCookieScheme, options =>
            {
                options.Cookie.Name = "OCID.External";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = cookieSecurePolicy;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
                options.SlidingExpiration = false;
            });

        var frontendUrl = FrontendUrl(configuration);

        var google = configuration.GetSection("Authentication:Google");
        if (IsConfigured(google))
            services.AddAuthentication().AddOpenIdConnect("google", options =>
            {
                // Google rejects the "offline_access" scope; it uses access_type=offline instead.
                ConfigureOpenIdConnect(options, google, cookieSecurePolicy, frontendUrl, "/signin-google",
                    "https://accounts.google.com", "openid", "profile", "email");
                options.Events.OnRedirectToIdentityProvider = context =>
                {
                    context.ProtocolMessage.SetParameter("access_type", "offline");
                    return Task.CompletedTask;
                };
            });

        var microsoft = configuration.GetSection("Authentication:Microsoft");
        if (IsConfigured(microsoft))
            services.AddAuthentication().AddOpenIdConnect("microsoft", options =>
            {
                var tenant = string.IsNullOrWhiteSpace(microsoft["TenantId"]) ? "common" : microsoft["TenantId"]!;
                ConfigureOpenIdConnect(options, microsoft, cookieSecurePolicy, frontendUrl, "/signin-microsoft",
                    $"https://login.microsoftonline.com/{tenant}/v2.0", "openid", "profile", "email",
                    "offline_access");

                // Multi-tenant endpoints publish a templated issuer, while each token carries its own tenant id.
                if (tenant is "common" or "organizations" or "consumers")
                    options.TokenValidationParameters.IssuerValidator = ValidateMicrosoftIssuer;
            });

        var github = configuration.GetSection("Authentication:GitHub");
        if (IsConfigured(github))
            services.AddAuthentication().AddOAuth("github", options =>
            {
                options.SignInScheme = ExternalCookieScheme;
                options.ClientId = github["ClientId"]!;
                options.ClientSecret = github["ClientSecret"]!;
                options.CallbackPath = "/signin-github";
                options.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
                options.TokenEndpoint = "https://github.com/login/oauth/access_token";
                options.UserInformationEndpoint = "https://api.github.com/user";
                options.SaveTokens = true;
                options.UsePkce = true;
                options.Scope.Add("read:user");
                options.Scope.Add("user:email");
                options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "id");
                options.ClaimActions.MapJsonKey(ClaimTypes.Name, "name");
                ConfigureCorrelationCookie(options.CorrelationCookie, cookieSecurePolicy);
                options.Events.OnCreatingTicket = async context =>
                {
                    await AddGitHubUserAsync(context);
                    await AddVerifiedGitHubEmailAsync(context);
                };
                options.Events.OnRemoteFailure = context => RedirectOnFailure(context, frontendUrl);
            });

        services.AddAuthorization();
        return services;
    }

    public static bool IsProviderConfigured(IConfiguration configuration, string provider)
    {
        var section = configuration.GetSection($"Authentication:{provider}");
        return IsConfigured(section);
    }

    private static bool IsConfigured(IConfigurationSection section) =>
        !string.IsNullOrWhiteSpace(section["ClientId"])
        && !string.IsNullOrWhiteSpace(section["ClientSecret"]);

    private static void ConfigureOpenIdConnect(
        OpenIdConnectOptions options,
        IConfigurationSection configuration,
        CookieSecurePolicy cookieSecurePolicy,
        string frontendUrl,
        string callbackPath,
        string authority,
        params string[] scopes)
    {
        options.SignInScheme = ExternalCookieScheme;
        options.ClientId = configuration["ClientId"]!;
        options.ClientSecret = configuration["ClientSecret"]!;
        options.CallbackPath = callbackPath;
        options.Authority = authority;
        options.ResponseType = OpenIdConnectResponseType.Code;
        // A GET callback lets the correlation and nonce cookies stay SameSite=Lax (works on http://localhost).
        options.ResponseMode = OpenIdConnectResponseMode.Query;
        ConfigureCorrelationCookie(options.CorrelationCookie, cookieSecurePolicy);
        ConfigureCorrelationCookie(options.NonceCookie, cookieSecurePolicy);
        options.Events.OnRemoteFailure = context => RedirectOnFailure(context, frontendUrl);
        options.UsePkce = true;
        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.Scope.Clear();
        foreach (var scope in scopes) options.Scope.Add(scope);
        options.ClaimActions.MapUniqueJsonKey(ClaimTypes.NameIdentifier, "sub");
        options.ClaimActions.MapUniqueJsonKey(ClaimTypes.Email, "email");
        options.ClaimActions.MapUniqueJsonKey(ClaimTypes.Name, "name");
        options.ClaimActions.MapUniqueJsonKey("email_verified", "email_verified");
    }

    private static void ConfigureCorrelationCookie(CookieBuilder cookie, CookieSecurePolicy securePolicy)
    {
        cookie.SameSite = SameSiteMode.Lax;
        cookie.SecurePolicy = securePolicy;
    }

    private static string ValidateMicrosoftIssuer(
        string issuer,
        SecurityToken token,
        TokenValidationParameters parameters)
    {
        if (token is JsonWebToken jwt
            && jwt.TryGetPayloadValue<string>("tid", out var tenantId)
            && Guid.TryParse(tenantId, out _)
            && issuer == $"https://login.microsoftonline.com/{tenantId}/v2.0")
            return issuer;

        throw new SecurityTokenInvalidIssuerException("Unexpected Microsoft token issuer.");
    }

    // The provider refused or the user cancelled: send the browser back to the front-end.
    private static Task RedirectOnFailure(RemoteFailureContext context, string frontendUrl)
    {
        context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(ExternalAuthenticationExtensions))
            .LogWarning(context.Failure, "External authentication failed");

        var linking = context.Properties?.Items.TryGetValue("ocid:flow", out var flow) == true && flow == "link";
        context.Response.Redirect(linking
            ? $"{frontendUrl}/connectors?external=link-failed"
            : $"{frontendUrl}/signin?error=external_failed");
        context.HandleResponse();
        return Task.CompletedTask;
    }

    // The generic OAuth handler does not read UserInformationEndpoint on its own.
    private static async Task AddGitHubUserAsync(OAuthCreatingTicketContext context)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.UserAgent.ParseAdd("OCID");

        using var response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted);
        response.EnsureSuccessStatusCode();

        using var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted));
        context.RunClaimActions(user.RootElement);
    }

    private static async Task AddVerifiedGitHubEmailAsync(OAuthCreatingTicketContext context)
    {
        var accessToken = context.AccessToken;
        if (string.IsNullOrWhiteSpace(accessToken)) return;

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user/emails");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.UserAgent.ParseAdd("OCID");

        using var response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted);
        if (!response.IsSuccessStatusCode) return;

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(context.HttpContext.RequestAborted),
            cancellationToken: context.HttpContext.RequestAborted);
        var email = document.RootElement.EnumerateArray()
            .FirstOrDefault(candidate =>
                candidate.TryGetProperty("primary", out var primary) && primary.GetBoolean()
                && candidate.TryGetProperty("verified", out var verified) && verified.GetBoolean());
        if (email.ValueKind != JsonValueKind.Object
            || !email.TryGetProperty("email", out var address)
            || string.IsNullOrWhiteSpace(address.GetString()))
            return;

        var identity = context.Identity;
        if (identity is null) return;
        identity.AddClaim(new Claim(ClaimTypes.Email, address.GetString()!));
        identity.AddClaim(new Claim("email_verified", "true"));
    }
}