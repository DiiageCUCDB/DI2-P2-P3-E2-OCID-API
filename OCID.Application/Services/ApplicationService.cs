using System.Buffers.Text;
using System.Security.Cryptography;
using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Applications;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Exceptions;
using OCID.Infrastructure.Interfaces;
using OCID.Infrastructure.Security;
// Dans le namespace OCID.Application, « Application » désigne le namespace : alias pour l'entité.
using ApplicationEntity = OCID.Infrastructure.Entities.Application;

namespace OCID.Application.Services;

public class ApplicationService : IApplicationService
{
    public const int MaxNameLength = 200;
    public const int MaxRedirectUris = 20;
    public const int MaxRedirectUriLength = 2000;

    private readonly IApplicationRepository _repository;
    private readonly Func<string, string> _hashSecret;

    /// <param name="repository">Dépôt des applications.</param>
    /// <param name="hashSecret">
    /// Fonction de hachage du secret ; <see cref="PasswordHasher.Hash"/> par défaut (paramètre prévu pour les tests).
    /// </param>
    public ApplicationService(IApplicationRepository repository, Func<string, string>? hashSecret = null)
    {
        _repository = repository;
        _hashSecret = hashSecret ?? PasswordHasher.Hash;
    }

    public async Task<Paged<ApplicationDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default)
    {
        var search = string.IsNullOrWhiteSpace(query.Q) ? null : query.Q.Trim();

        var (applications, total) = await _repository.QueryAsync(search, query.Skip, query.Take, cancellationToken);

        return new Paged<ApplicationDto>(applications.Select(ToDto).ToList(), total, query.Skip, query.Take);
    }

    public async Task<ServiceResult<ApplicationDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var application = await _repository.GetByIdAsync(id, cancellationToken);
        return application is null
            ? ServiceResult<ApplicationDto>.NotFound(NotFoundMessage(id))
            : ServiceResult<ApplicationDto>.Ok(ToDto(application));
    }

    public async Task<ServiceResult<ApplicationCredentialsDto>> CreateAsync(
        CreateApplicationRequest request, CancellationToken cancellationToken = default)
    {
        var (name, nameError) = NormalizeName(request.Name);
        if (nameError is not null) return ServiceResult<ApplicationCredentialsDto>.Invalid(nameError);

        var (redirectUris, uriError) = NormalizeRedirectUris(request.RedirectUris);
        if (uriError is not null) return ServiceResult<ApplicationCredentialsDto>.Invalid(uriError);

        var (scopeIds, scopeError) = await ResolveScopesAsync(request.Scopes, cancellationToken);
        if (scopeError is not null) return ServiceResult<ApplicationCredentialsDto>.Invalid(scopeError);

        var secret = request.IsConfidential ? GenerateSecret() : null;

        try
        {
            var created = await _repository.AddAsync(
                new ApplicationEntity
                {
                    Name = name,
                    ClientId = GenerateClientId(),
                    ClientSecretHash = secret is null ? null : _hashSecret(secret),
                    IsFirstParty = request.IsFirstParty,
                },
                scopeIds,
                redirectUris,
                cancellationToken);

            return ServiceResult<ApplicationCredentialsDto>.Created(new ApplicationCredentialsDto(ToDto(created), secret));
        }
        catch (ConflictException exception)
        {
            // Collision de ClientId (128 bits aléatoires) : en pratique impossible, mais on ne renvoie pas de 500.
            return ServiceResult<ApplicationCredentialsDto>.Conflict(exception.Message);
        }
    }

    public async Task<ServiceResult<ApplicationDto>> UpdateAsync(
        Guid id, UpdateApplicationRequest request, CancellationToken cancellationToken = default)
    {
        var (name, nameError) = NormalizeName(request.Name);
        if (nameError is not null) return ServiceResult<ApplicationDto>.Invalid(nameError);

        var (redirectUris, uriError) = NormalizeRedirectUris(request.RedirectUris);
        if (uriError is not null) return ServiceResult<ApplicationDto>.Invalid(uriError);

        if (await _repository.GetByIdAsync(id, cancellationToken) is null)
            return ServiceResult<ApplicationDto>.NotFound(NotFoundMessage(id));

        var (scopeIds, scopeError) = await ResolveScopesAsync(request.Scopes, cancellationToken);
        if (scopeError is not null) return ServiceResult<ApplicationDto>.Invalid(scopeError);

        ApplicationEntity? updated;
        try
        {
            updated = await _repository.UpdateAsync(
                id, name, request.IsFirstParty, scopeIds, redirectUris, cancellationToken);
        }
        catch (ConflictException exception)
        {
            // Écritures concurrentes : les tentatives du dépôt sont épuisées.
            return ServiceResult<ApplicationDto>.Conflict(exception.Message);
        }

        // Supprimée entre-temps par une autre requête.
        return updated is null
            ? ServiceResult<ApplicationDto>.NotFound(NotFoundMessage(id))
            : ServiceResult<ApplicationDto>.Ok(ToDto(updated));
    }

    public async Task<ServiceResult<ApplicationCredentialsDto>> RegenerateSecretAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var application = await _repository.GetByIdAsync(id, cancellationToken);
        if (application is null)
            return ServiceResult<ApplicationCredentialsDto>.NotFound(NotFoundMessage(id));

        if (application.ClientSecretHash is null)
            return ServiceResult<ApplicationCredentialsDto>.Conflict(
                "Public clients have no secret (PKCE only).");

        var secret = GenerateSecret();
        var updated = await _repository.UpdateSecretHashAsync(id, _hashSecret(secret), cancellationToken);

        return updated is null
            ? ServiceResult<ApplicationCredentialsDto>.NotFound(NotFoundMessage(id))
            : ServiceResult<ApplicationCredentialsDto>.Ok(new ApplicationCredentialsDto(ToDto(updated), secret));
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => await _repository.DeleteAsync(id, cancellationToken)
            ? ServiceResult.Success()
            : ServiceResult.NotFound(NotFoundMessage(id));

    // ---------- helpers ----------

    /// <summary>32 caractères hexadécimaux (128 bits aléatoires).</summary>
    internal static string GenerateClientId() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    /// <summary>43 caractères base64url (256 bits aléatoires).</summary>
    internal static string GenerateSecret() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    private static string NotFoundMessage(Guid id) => $"Application '{id}' not found.";

    private static (string Name, string? Error) NormalizeName(string? raw)
    {
        var name = raw?.Trim() ?? string.Empty;
        if (name.Length == 0) return (name, "Application name is required.");
        if (name.Length > MaxNameLength) return (name, $"Application name too long (max {MaxNameLength}).");
        return (name, null);
    }

    /// <summary>
    /// Trim, retire les vides et les doublons, puis vérifie chaque URI (RFC 6749 §3.1.2 + bonnes pratiques OAuth) :
    /// absolue, sans fragment, en <c>https</c> — <c>http</c> n'est accepté que sur une adresse loopback (dev local).
    /// </summary>
    private static (IReadOnlyList<string> Uris, string? Error) NormalizeRedirectUris(IReadOnlyList<string>? requested)
    {
        var uris = (requested ?? [])
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (uris.Count > MaxRedirectUris)
            return ([], $"Too many redirect URIs (max {MaxRedirectUris}).");

        var invalid = uris.Where(u => !IsValidRedirectUri(u)).ToList();
        if (invalid.Count > 0)
            return ([], $"Invalid redirect URI(s): {string.Join(", ", invalid)}. "
                        + "Expected an absolute https URI without fragment (http allowed on loopback only).");

        return (uris, null);
    }

    private static bool IsValidRedirectUri(string value)
    {
        if (value.Length > MaxRedirectUriLength) return false;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return false;
        if (value.Contains('#')) return false;

        return uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback);
    }

    private async Task<(IReadOnlyCollection<Guid> ScopeIds, string? Error)> ResolveScopesAsync(
        IReadOnlyList<string>? requested, CancellationToken ct)
    {
        var names = (requested ?? [])
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (names.Count == 0) return ([], null);

        var found = await _repository.GetScopesByNamesAsync(names, ct);

        var unknown = names.Except(found.Select(s => s.Name), StringComparer.Ordinal).ToList();
        if (unknown.Count > 0)
            return ([], $"Unknown scope(s): {string.Join(", ", unknown)}.");

        return (found.Select(s => s.Id).ToList(), null);
    }

    private static ApplicationDto ToDto(ApplicationEntity application) => new(
        application.Id,
        application.Name,
        application.ClientId,
        application.ClientSecretHash is not null,
        application.IsFirstParty,
        application.RedirectUris.Select(u => u.Uri).Order(StringComparer.Ordinal).ToList(),
        application.AllowedScopes.Select(s => s.Scope.Name).Order(StringComparer.Ordinal).ToList(),
        application.CreatedAt,
        application.UpdatedAt);
}
