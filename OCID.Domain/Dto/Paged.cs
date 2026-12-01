namespace OCID.Domain.Dto;

/// <summary>
/// Page de résultats.
/// </summary>
/// <param name="Items">Éléments de la page.</param>
/// <param name="Total">Nombre total d'éléments correspondant au filtre (toutes pages confondues).</param>
/// <param name="Skip">Décalage réellement appliqué.</param>
/// <param name="Take">Taille de page réellement appliquée.</param>
public sealed record Paged<T>(IReadOnlyList<T> Items, int Total, int Skip, int Take);