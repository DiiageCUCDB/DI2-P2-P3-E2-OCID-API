namespace OCID.Domain.Dto;

/// <summary>
/// Corps d'une requête <c>QUERY</c> paginée. Tous les champs sont facultatifs.
/// </summary>
/// <param name="Q">Texte recherché (nom ou description).</param>
/// <param name="Skip">Nombre d'éléments à ignorer (0 par défaut).</param>
/// <param name="Take">Taille de la page (20 par défaut, 100 au maximum).</param>
public sealed record PageQuery
{
    public const int DefaultTake = 20;
    public const int MaxTake = 100;

    public PageQuery(string? q = null, int? skip = null, int? take = null)
    {
        Q = q;
        Skip = Math.Max(0, skip ?? 0);
        Take = take is null ? DefaultTake : Math.Clamp(take.Value, 1, MaxTake);
    }

    public string? Q { get; init; }
    public int Skip { get; init; }
    public int Take { get; init; }
}