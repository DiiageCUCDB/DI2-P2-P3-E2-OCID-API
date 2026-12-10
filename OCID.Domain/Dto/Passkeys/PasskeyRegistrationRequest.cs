using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace OCID.Domain.Dto.Passkeys;

/// <summary>Réponse du navigateur à navigator.credentials.create(), pour enregistrer une passkey.</summary>
/// <param name="FlowId">Identifiant reçu avec les options d'enregistrement.</param>
/// <param name="Credential">Objet PublicKeyCredential renvoyé par le navigateur, sérialisé en JSON.</param>
/// <param name="Name">Nom lisible de la passkey, par exemple « MacBook d'Issam ».</param>
public sealed record PasskeyRegistrationRequest(
    [property: Required, StringLength(64)] string FlowId,
    JsonElement Credential,
    [property: StringLength(100)] string? Name);
