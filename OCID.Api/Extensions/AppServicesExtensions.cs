using OCID.Application.Interfaces;
using OCID.Application.Services;
using OCID.Application.Services.Authentication;

namespace OCID.Api.Extensions;

public static class AppServicesExtensions
{
    /// <summary>
    /// Ajoute tous les services de l'application.
    /// </summary>
    /// <param name="services">Collection de services à compléter.</param>
    /// <returns>La même collection, pour chaîner les appels.</returns>
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddScoped<ILogService, LogService>();
        services.AddScoped<IScopeService, ScopeService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IUserRoleService, UserRoleService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IExternalIdentityService, ExternalIdentityService>();
        services.AddScoped<IPasskeyService, PasskeyService>();
        services.AddSingleton<SecretProtector>();
        services.AddOptions<MfaTokenOptions>().BindConfiguration(MfaTokenOptions.SectionName);
        services.AddSingleton<MfaTokenService>();
        return services;
    }
}