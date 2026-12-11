using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

/// <summary>
/// Passkey (identifiant WebAuthn / FIDO2) enregistrée par un utilisateur.
/// La clé privée reste sur l'appareil : le serveur ne garde que la clé publique, qui sert à vérifier les signatures.
/// </summary>
[Index(nameof(CredentialId), IsUnique = true)]
[Index(nameof(UserId))]
public class UserPasskey
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid UserId { get; set; }

    /// <summary>Identifiant de la clé, choisi par l'appareil (1023 octets au plus selon la spécification).</summary>
    [MaxLength(1023)]
    public byte[] CredentialId { get; set; } = default!;

    /// <summary>Clé publique au format COSE, utilisée pour vérifier chaque connexion.</summary>
    public byte[] PublicKey { get; set; } = default!;

    /// <summary>Compteur de signatures renvoyé par l'appareil : s'il recule, la clé a peut-être été clonée.</summary>
    public long SignCount { get; set; }

    /// <summary>Modèle d'appareil (AAGUID) déclaré à l'enregistrement.</summary>
    public Guid AaGuid { get; set; }

    /// <summary>Moyens de communication supportés (internal, usb, nfc...), séparés par des virgules.</summary>
    [MaxLength(200)]
    public string? Transports { get; set; }

    /// <summary>La passkey peut être synchronisée entre appareils (iCloud, Google...).</summary>
    public bool IsBackupEligible { get; set; }

    /// <summary>La passkey est actuellement sauvegardée dans un gestionnaire synchronisé.</summary>
    public bool IsBackedUp { get; set; }

    /// <summary>Nom lisible choisi par l'utilisateur, par exemple « MacBook d'Issam ».</summary>
    [MaxLength(100)]
    public string Name { get; set; } = default!;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastUsedAt { get; set; }

    public User User { get; set; } = default!;
}
