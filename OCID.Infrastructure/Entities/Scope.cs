using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[Index(nameof(Name), IsUnique = true)]
public class Scope
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [MaxLength(100)]
    public string Name { get; set; } = default!;

    [MaxLength(500)]
    public string? Description { get; set; }
}