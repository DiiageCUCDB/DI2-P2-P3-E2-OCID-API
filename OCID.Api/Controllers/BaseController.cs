using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto.ExternalIdentity;

//using OCID.Domain.Dto.Auth;

namespace OCID.Api.Controllers;

/// <summary>
/// Contrôleur de base de l'API OCID : porte le comportement commun à tous les contrôleurs qui en héritent.
/// </summary>
/// <remarks>
/// L'attribut <c>[ApiController]</c> active pour toutes les classes dérivées :
/// <list type="bullet">
/// <item><description>la validation automatique du corps des requêtes (annotations <c>[Required]</c>, <c>[StringLength]</c>...) : un modèle invalide renvoie directement un <c>400 Bad Request</c> au format <c>ProblemDetails</c>, sans que l'action soit appelée ;</description></item>
/// <item><description>l'inférence des sources de binding (<c>[FromBody]</c> pour un type complexe, <c>[FromRoute]</c> pour un paramètre présent dans la route) ;</description></item>
/// </list>
/// Elle fournit aussi <see cref="LogAsync"/> et <see cref="CurrentUserId"/> aux contrôleurs dérivés.
/// </remarks>
[ApiController]
public abstract class BaseController : ControllerBase
{
    protected static readonly (string Id, string Name)[] Providers =
    [
        ("github", "GitHub"),
        ("microsoft", "Microsoft"),
        ("google", "Google"),
    ];

    private readonly ILogService _logService;

    protected BaseController(ILogService logService) => _logService = logService;

    private ILogger Logger =>
        HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());

    protected string? ClientIp
    {
        get
        {
            var ip = HttpContext.Connection.RemoteIpAddress;
            if (ip is null) return null;
            return (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString();
        }
    }

    protected Guid? CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>Id de l'application cliente (claim "client_id"), ou null.</summary>
    protected Guid? CurrentApplicationId =>
        Guid.TryParse(User.FindFirstValue("client_id"), out var id) ? id : null;

    protected async Task LogAsync(
        string eventName,
        Guid? userId = null,
        Guid? applicationId = null,
        CancellationToken ct = default)
    {
        try
        {
            await _logService.CreateAsync(
                eventName,
                userId ?? CurrentUserId,
                applicationId ?? CurrentApplicationId,
                ClientIp,
                ct);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to write audit log {Event}", eventName);
        }
    }

    protected ActionResult<T> ToActionResult<T>(ServiceResult<T> result) =>
        result.IsSuccess ? Ok(result.Value) : ToProblem(result);

    protected ObjectResult ToProblem(ServiceResult result)
    {
        var status = result.Status switch
        {
            ResultStatus.NotFound => StatusCodes.Status404NotFound,
            ResultStatus.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

        return Problem(detail: result.Error, statusCode: status);
    }

    protected static ExternalProviderProfile CreateProfile(
        string provider,
        ClaimsPrincipal principal,
        AuthenticationProperties properties)
    {
        var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? principal.FindFirstValue("sub")
                      ?? principal.FindFirstValue("id")
                      ?? string.Empty;
        var email = principal.FindFirstValue(ClaimTypes.Email)
                    ?? principal.FindFirstValue("email")
                    ?? principal.FindFirstValue("preferred_username");
        // Never create an account from an address the provider says it has not verified.
        if (string.Equals(principal.FindFirstValue("email_verified"), "false", StringComparison.OrdinalIgnoreCase))
            email = null;
        DateTimeOffset? expiresAt = DateTimeOffset.TryParse(properties.GetTokenValue("expires_at"), out var expiry)
            ? expiry
            : null;

        return new ExternalProviderProfile(
            provider,
            subject,
            email,
            principal.FindFirstValue(ClaimTypes.Name) ?? principal.FindFirstValue("name"),
            properties.GetTokenValue("access_token"),
            properties.GetTokenValue("refresh_token"),
            expiresAt,
            properties.GetTokenValue("scope"));
    }

    
}