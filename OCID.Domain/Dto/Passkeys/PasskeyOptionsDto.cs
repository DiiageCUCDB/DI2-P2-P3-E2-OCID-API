using System.Text.Json;

namespace OCID.Domain.Dto.Passkeys;

/// <summary>Début d'une cérémonie WebAuthn.</summary>
/// <param name="FlowId">Identifiant à renvoyer avec la réponse du navigateur, pour retrouver le challenge.</param>
/// <param name="Options">Options à passer telles quelles à navigator.credentials.create() ou .get().</param>
public sealed record PasskeyOptionsDto(string FlowId, JsonElement Options);
