using System.Data;
using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Interfaces;

public interface IScopeRepository
{
    /// <remarks>Un filtre <c>null</c> ou vide est ignoré ; les filtres se cumulent.</remarks>
    Task<List<Scope>> GetAllAsync(
        string? name = null,
        string? description = null,
        CancellationToken cancellationToken = default);

    Task<Scope?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <exception cref="DuplicateNameException">Un autre scope porte déjà ce nom.</exception>
    Task<Scope> AddAsync(Scope scope, CancellationToken cancellationToken = default);

    /// <returns><c>false</c> si le scope n'existe pas.</returns>
    /// <exception cref="DuplicateNameException">Un autre scope porte déjà ce nom.</exception>
    Task<bool> UpdateAsync(Scope scope, CancellationToken cancellationToken = default);

    /// <returns><c>false</c> si le scope n'existe pas ou est encore attribué.</returns>
    Task<bool> DeleteUnusedAsync(Guid id, CancellationToken cancellationToken = default);
}
