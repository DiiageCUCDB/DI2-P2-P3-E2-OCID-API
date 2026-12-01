
namespace OCID.Domain.Dto
{
    public sealed record UserScopeDto(
        Guid UserId,
        Guid ScopeId,
        Guid? GrantedById,
        DateTimeOffset GrantedAt,
        DateTimeOffset? DeactivatedAt
    );

    public sealed record CreateUserScopeRequest(
        Guid UserId,
        Guid ScopeId,
        Guid? GrantedById = null
    );

    public sealed record UpdateUserScopeRequest(
        Guid? GrantedById,
        DateTimeOffset? DeactivatedAt
    );
}
