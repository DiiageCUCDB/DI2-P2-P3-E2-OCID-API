using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Data;

/// <summary>
/// Contexte Entity Framework Core de la base SQL Server de l'API.
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>Initialise le contexte avec les options configurées par <c>AddDatabase</c>.</summary>
    /// <param name="options">Options du contexte (fournisseur SQL Server, chaîne de connexion).</param>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();
    public DbSet<UserPasskey> UserPasskeys => Set<UserPasskey>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Scope> Scopes => Set<Scope>();
    public DbSet<RoleScope> RoleScopes => Set<RoleScope>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserScope> UserScopes => Set<UserScope>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<ApplicationScope> ApplicationScopes => Set<ApplicationScope>();
    public DbSet<ApplicationRedirectUri> ApplicationRedirectUris => Set<ApplicationRedirectUri>();
    public DbSet<Token> Tokens => Set<Token>();
    public DbSet<LogEntry> Logs => Set<LogEntry>();
    public DbSet<UserApplicationMfa> UserApplicationMfas => Set<UserApplicationMfa>();

    /// <summary>
    /// Décrit le modèle de données : clés, colonnes obligatoires, conversion des énumérations en texte et relation incident → notes.
    /// </summary>
    /// <param name="mb">Constructeur de modèle fourni par EF Core.</param>
    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);
    }
}