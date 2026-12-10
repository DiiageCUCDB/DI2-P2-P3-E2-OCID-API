using OCID.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OCID.Api.Extensions;

/// <summary>
/// Configure l'accès à la base de données SQL Server via Entity Framework Core.
/// </summary>
public static class DatabaseExtensions
{
    /// <summary>
    /// Enregistre <c>IDbContextFactory&lt;AppDbContext&gt;</c> et <c>AppDbContext</c> (scoped)
    /// avec la chaîne de connexion <c>DefaultConnection</c>.
    /// </summary>
    /// <param name="services">Collection de services à compléter.</param>
    /// <param name="config">Configuration contenant la section <c>ConnectionStrings</c>.</param>
    /// <param name="env">Environnement d'hébergement (non utilisé pour l'instant).</param>
    /// <returns>La même collection, pour chaîner les appels.</returns>
    /// <exception cref="InvalidOperationException">
    /// La chaîne de connexion est absente ou vide ; elle est lue au moment où le contexte est résolu, pas au démarrage.
    /// Elle se définit par la variable d'environnement <c>ConnectionStrings__DefaultConnection</c>.
    /// </exception>
    /// <remarks>
    /// <para>
    /// La fabrique est nécessaire aux dépôts qui ouvrent leur propre contexte, indépendamment de la requête
    /// (par exemple <c>UserRepository</c> et <c>UserScopeRepository</c>).
    /// <c>AddDbContext</c> seul n'enregistre pas cette fabrique.
    /// </para>
    /// <para>
    /// Le <c>AppDbContext</c> scoped est créé par la fabrique : les deux partagent donc la même configuration,
    /// et les contrôleurs / services qui injectent <c>AppDbContext</c> continuent de fonctionner.
    /// </para>
    /// <para>
    /// L'avertissement <c>PendingModelChangesWarning</c> est ignoré : EF Core ne lève plus d'exception quand le modèle diffère de la dernière migration.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddDatabase(this IServiceCollection services,
        IConfiguration config)
    {
        void Configure(IServiceProvider sp, DbContextOptionsBuilder options)
        {
            var connectionString = config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Chaîne de connexion absente : définir la variable d'environnement " +
                    "ConnectionStrings__DefaultConnection.");
            }

             options.UseSqlServer(connectionString, sqlOptions =>
{
    sqlOptions.EnableRetryOnFailure(
        maxRetryCount: 5,
        maxRetryDelay: TimeSpan.FromSeconds(10),
        errorNumbersToAdd: null);
});            

            options.ConfigureWarnings(w =>
                w.Ignore(RelationalEventId.PendingModelChangesWarning));
        }

        // Fabrique (singleton par défaut) : pour les services qui créent leurs propres contextes
        services.AddDbContextFactory<AppDbContext>(Configure);

        // Contexte classique, un par requête, créé par la fabrique
        services.AddScoped(sp =>
            sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

        return services;
    }
}
