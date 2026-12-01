using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OCID.Infrastructure.Entities;

[PrimaryKey(nameof(ApplicationId), nameof(ScopeId))]
public class ApplicationScope
{
    public Guid ApplicationId { get; set; }
    [ForeignKey(nameof(ApplicationId))]
    public Application Application { get; set; } = default!;

    public Guid ScopeId { get; set; }
    [ForeignKey(nameof(ScopeId))]
    public Scope Scope { get; set; } = default!;
}