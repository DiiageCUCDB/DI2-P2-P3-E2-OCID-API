namespace OCID.Domain.Dto;

/// <summary>Scope renvoyé par l'API.</summary>
public class ScopeResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public string? Description { get; set; }
}
