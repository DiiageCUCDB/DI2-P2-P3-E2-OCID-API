using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace OCID.Domain.Dto.Passkeys;

/// <summary>Réponse du navigateur à navigator.credentials.get(), pour se connecter avec une passkey.</summary>
/// <param name="FlowId">Identifiant reçu avec les options de connexion.</param>
/// <param name="Credential">Objet PublicKeyCredential renvoyé par le navigateur, sérialisé en JSON.</param>
public sealed record PasskeyLoginRequest(
    [property: Required, StringLength(64)] string FlowId,
    JsonElement Credential);
