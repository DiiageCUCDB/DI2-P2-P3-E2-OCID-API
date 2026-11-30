using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Table("Logs")]
[Index(nameof(Timestamp))]
public class LogEntry
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [MaxLength(100)]
    public string Event { get; set; } = default!;

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    // No navigation or FK on purpose: logs must survive user/app deletion
    public Guid? UserId { get; set; }
    public Guid? ApplicationId { get; set; }

    [MaxLength(45)]
    public string? IpAddress { get; set; }
}