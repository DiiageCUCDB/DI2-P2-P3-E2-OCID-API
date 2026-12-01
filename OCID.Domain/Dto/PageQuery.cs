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

    // Les types des paramètres doivent correspondre à ceux des propriétés (int, pas int?) : sinon System.Text.Json
    // refuse d'utiliser ce constructeur et la désérialisation du corps d'une requête QUERY échoue (500).
    // Un champ absent du JSON prend la valeur par défaut du paramètre.
    public PageQuery(string? q = null, int skip = 0, int take = DefaultTake)
    {
        Q = q;
        Skip = Math.Max(0, skip);
        Take = Math.Clamp(take, 1, MaxTake);
    }

    public string? Q { get; init; }
    public int Skip { get; init; }
    public int Take { get; init; }
}