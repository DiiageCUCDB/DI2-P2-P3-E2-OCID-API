using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Account;
using OCID.Domain.Dto.Applications;

namespace OCID.Application.Services;

public class AccountService : IAccountService
{
    private readonly IUserService _users;
    private readonly IApplicationService _applications;
    private readonly IExternalIdentityService _externalIdentity;

    public AccountService(
        IUserService users,
        IApplicationService applications,
        IExternalIdentityService externalIdentity)
    {
        _users = users;
        _applications = applications;
        _externalIdentity = externalIdentity;
    }

    public async Task<ServiceResult<MeDto>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdWithPermissionsAsync(userId, cancellationToken);
        if (user is null)
            return ServiceResult<MeDto>.NotFound("The current user was not found.");

        var grantedScopes = user.UserScopes
            .Where(userScope => userScope.DeactivatedAt is null)
            .Select(userScope => userScope.Scope.Name)
            .Concat(user.UserRoles.SelectMany(userRole =>
                userRole.Role.RoleScopes.Select(roleScope => roleScope.Scope.Name)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var applications = await GetApplicationsAsync(cancellationToken);
        var visibleApplications = applications
            .Where(application => application.Scopes.Count == 0
                                 || application.Scopes.Any(grantedScopes.Contains))
            .Select(application => new MeApplicationDto(
                application.Id,
                application.Name,
                application.ClientId,
                application.Scopes
                    .Where(grantedScopes.Contains)
                    .OrderBy(scope => scope, StringComparer.Ordinal)
                    .ToArray()))
            .ToArray();

        return ServiceResult<MeDto>.Ok(new MeDto(
            user.Id,
            user.Email,
            user.IsOverlord,
            user.CreatedAt,
            user.UpdatedAt,
            visibleApplications));
    }

    public async Task<ServiceResult<MeSecurityDto>> GetSecurityAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return ServiceResult<MeSecurityDto>.NotFound("The current user was not found.");

        var connections = await _externalIdentity.GetExternalConnectionsAsync(userId, cancellationToken);
        var providers = connections
            .Select(connection => connection.Provider)
            .OrderBy(provider => provider, StringComparer.Ordinal)
            .ToArray();

        return ServiceResult<MeSecurityDto>.Ok(new MeSecurityDto(
            !string.IsNullOrWhiteSpace(user.PasswordHash),
            providers));
    }

    private async Task<IReadOnlyList<ApplicationDto>> GetApplicationsAsync(CancellationToken cancellationToken)
    {
        var applications = new List<ApplicationDto>();
        var skip = 0;

        while (true)
        {
            var page = await _applications.QueryAsync(
                new PageQuery(skip: skip, take: PageQuery.MaxTake),
                cancellationToken);
            applications.AddRange(page.Items);

            if (page.Items.Count == 0 || applications.Count >= page.Total)
                return applications;

            skip = applications.Count;
        }
    }
}