using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OCID.Infrastructure.Entities
{
    /// <summary>
    /// Configuration du TOTP (2e facteur) d'un utilisateur pour une application donnée.
    /// Une seule ligne par couple utilisateur/application : le secret est donc propre à chaque application.
    /// </summary>
    [Index(nameof(UserId), nameof(ApplicationId), IsUnique = true)]
    public class UserApplicationMfa
    {
        /// <summary>Identifiant de la ligne.</summary>
        [Key]
        public Guid Id { get; set; }

        /// <summary>Utilisateur concerné.</summary>
        [ForeignKey(nameof(User))]
        public Guid UserId { get; set; } = default!;

        /// <summary>Application concernée.</summary>
        [ForeignKey(nameof(ApplicationId))]
        public Guid ApplicationId { get; set; } = default!;

        /// <summary>Vrai tant que l'utilisateur n'a pas configuré son authenticator.</summary>
        public bool FirstConnexion { get; set; } = true;
        
        /// <summary>Secret TOTP définitif, chiffré (AES-GCM). Null avant la configuration.</summary>
        public string? SecretEncrypted { get; set; }

        /// <summary>Secret généré mais pas encore confirmé par un premier code valide, chiffré.</summary>
        public string? PendingSecretEncrypted { get; set; }

        /// <summary>Date de la confirmation du premier code.</summary>
        public DateTime? ConfiguredAt { get; set; }

        /// <summary>Dernière période de 30 s acceptée. Empêche de rejouer un même code.</summary>
        public long LastUsedTimeStep { get; set; }

        /// <summary>Nombre de codes faux consécutifs.</summary>
        public int FailedAttempts { get; set; }

        /// <summary>Date de fin de blocage après trop d'échecs. Null si non bloqué.</summary>
        public DateTimeOffset? LockedUntil { get; set; }
    }
}
