namespace OCID.Application.Services.Authentication;

/// <summary>
/// Clé de signature du mfaToken, liée à la section <c>Jwt</c> (variable d'environnement <c>Jwt__Key</c>,
/// jamais dans un fichier versionné). Clé Base64 d'au moins 32 octets.
/// </summary>
public sealed class MfaTokenOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
}
