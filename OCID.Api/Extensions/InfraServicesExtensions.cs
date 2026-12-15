using OCID.Application.Interfaces;
using OCID.Application.Services;
using OCID.Infrastructure.Interfaces;
using OCID.Infrastructure.Repositories;

namespace OCID.Api.Extensions;

public static class InfraServicesExtensions
{
    /// <summary>
    /// Ajoute tous les services de l'infraa.
    /// </summary>
    /// <param name="services">Collection de services à compléter.</param>
    /// <returns>La même collection, pour chaîner les appels.</returns>
    public static IServiceCollection AddInfraServices(this IServiceCollection services)
    {
        services.AddScoped<ILogRepository, LogRepository>();
        services.AddScoped<IScopeRepository, ScopeRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserRoleRepository, UserRoleRepository>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IExternalIdentityRepository, ExternalIdentityRepository>();
        services.AddScoped<IPasskeyRepository, PasskeyRepository>();
        services.AddScoped<IPasskeyChallengeRepository, PasskeyChallengeRepository>();
        return services;
    }
}