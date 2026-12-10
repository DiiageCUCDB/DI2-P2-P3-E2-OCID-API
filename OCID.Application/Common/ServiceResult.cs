namespace OCID.Application.Common;

/// <summary>Issue d'une opération de service, que le contrôleur traduit en code HTTP.</summary>
public enum ResultStatus
{
    Ok,
    Created,
    NotFound,
    Conflict,
    Invalid,
}

/// <summary>Résultat d'une opération sans valeur de retour.</summary>
public class ServiceResult
{
    protected ServiceResult(ResultStatus status, string? error)
    {
        Status = status;
        Error = error;
    }

    public ResultStatus Status { get; }

    /// <summary>Message d'erreur, renseigné quand l'opération échoue avec le pourquoi.</summary>
    public string? Error { get; }

    public bool IsSuccess => Status is ResultStatus.Ok or ResultStatus.Created;

    public static ServiceResult Success() => new(ResultStatus.Ok, null);
    public static ServiceResult NotFound(string error) => new(ResultStatus.NotFound, error);
    public static ServiceResult Conflict(string error) => new(ResultStatus.Conflict, error);
    public static ServiceResult Invalid(string error) => new(ResultStatus.Invalid, error);
}

/// <summary>Résultat d'une opération qui retourne une valeur en cas de succès.</summary>
public sealed class ServiceResult<T> : ServiceResult
{
    private ServiceResult(ResultStatus status, T? value, string? error) : base(status, error) => Value = value;

    public T? Value { get; }

    public static ServiceResult<T> Ok(T value) => new(ResultStatus.Ok, value, null);
    public static ServiceResult<T> Created(T value) => new(ResultStatus.Created, value, null);
    public static new ServiceResult<T> NotFound(string error) => new(ResultStatus.NotFound, default, error);
    public static new ServiceResult<T> Conflict(string error) => new(ResultStatus.Conflict, default, error);
    public static new ServiceResult<T> Invalid(string error) => new(ResultStatus.Invalid, default, error);
}
