using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Index(nameof(ApplicationId))]
public class ApplicationRedirectUri
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ApplicationId { get; set; }
    [ForeignKey(nameof(ApplicationId))]
    public Application Application { get; set; } = default!;

    [MaxLength(2000)]
    public string Uri { get; set; } = default!;
}