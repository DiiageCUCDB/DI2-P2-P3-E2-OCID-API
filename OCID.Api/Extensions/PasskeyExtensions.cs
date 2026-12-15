using Fido2NetLib;

namespace OCID.Api.Extensions;

public static class PasskeyExtensions
{
    /// <summary>
    /// Configure Fido2NetLib depuis la section « Passkeys ». La passkey est liée au domaine (RP ID) : il doit
    /// correspondre au site où tourne le front, et l'origine du navigateur doit figurer dans <c>Origins</c>.
    /// </summary>
    /// <param name="services">Collection de services à compléter.</param>
    /// <param name="configuration">Configuration de l'application.</param>
    /// <returns>La même collection, pour chaîner les appels.</returns>
    public static IServiceCollection AddPasskeys(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Passkeys");
        var origins = section.GetSection("Origins").Get<string[]>() is { Length: > 0 } configured
            ? configured
            : [ExternalAuthenticationExtensions.FrontendUrl(configuration)];

        var fido2Configuration = new Fido2Configuration
        {
            ServerDomain = section["ServerDomain"] ?? "localhost",
            ServerName = section["ServerName"] ?? "OCID Security Server",
            Origins = origins.Select(origin => origin.TrimEnd('/')).ToHashSet(StringComparer.OrdinalIgnoreCase),
        };

        services.AddSingleton<IFido2>(new Fido2(fido2Configuration));
        return services;
    }
}
