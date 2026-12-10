namespace OCID.Domain.Dto.Passkeys;

/// <summary>Passkey telle que l'utilisateur la voit dans ses paramètres de sécurité : jamais la clé elle-même.</summary>
public sealed record PasskeyDto(
    Guid Id,
    string Name,
    bool IsBackedUp,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastUsedAt);
