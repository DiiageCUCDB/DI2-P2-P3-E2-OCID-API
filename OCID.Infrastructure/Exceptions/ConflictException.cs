namespace OCID.Infrastructure.Exceptions;

/// <summary>
/// Levée par un dépôt quand une écriture entre en conflit avec l'état de la base (typiquement un index unique
/// violé par une requête concurrente). Le message est destiné à l'appelant : la couche Application le renvoie
/// tel quel dans un résultat « conflit ».
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }

    public ConflictException(string message, Exception innerException) : base(message, innerException) { }
}