namespace OCID.Domain.Dto.Role;

/// <summary>
/// Rôle tel qu'exposé par l'API.
/// </summary>
/// <param name="Id">Identifiant du rôle.</param>
/// <param name="Name">Nom unique du rôle.</param>
/// <param name="Description">Description facultative.</param>
/// <param name="Scopes">Noms des scopes accordés par le rôle, triés par ordre alphabétique.</param>
public sealed record RoleDto(Guid Id, string Name, string? Description, IReadOnlyList<string> Scopes);
