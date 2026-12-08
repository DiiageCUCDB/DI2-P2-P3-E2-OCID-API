namespace OCID.Domain.Dto.Applications;

/// <summary>
/// Réponse d'une création d'application ou d'une régénération de secret.
/// </summary>
/// <param name="Application">L'application.</param>
/// <param name="ClientSecret">
/// Secret en clair, renvoyé <b>une seule fois</b> : seul son hash est stocké, il ne peut plus être relu ensuite.
/// <c>null</c> pour un client public.
/// </param>
public sealed record ApplicationCredentialsDto(ApplicationDto Application, string? ClientSecret);
