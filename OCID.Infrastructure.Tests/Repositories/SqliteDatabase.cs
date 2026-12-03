using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OCID.Infrastructure.Data;

namespace OCID.Infrastructure.Tests.Repositories;

/// <summary>
/// Base SQLite en mémoire, propre à chaque test : schéma créé depuis le modèle EF Core, clés étrangères et cascades
/// actives. Chaque appel à <see cref="CreateContext"/> ouvre un nouveau contexte sur la même connexion, pour séparer
/// la préparation des données, l'appel testé et la vérification (comme des requêtes HTTP distinctes).
/// </summary>
internal sealed class SqliteDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public SqliteDatabase()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public AppDbContext CreateContext(params IInterceptor[] interceptors) =>
        new SqliteAppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(interceptors)
            .Options);

    public void Dispose() => _connection.Dispose();

    /// <summary>
    /// SQL Server génère la colonne <c>rowversion</c> ; SQLite non : on lui donne une valeur par défaut pour que
    /// l'insertion respecte la contrainte NOT NULL.
    /// </summary>
    private sealed class SqliteAppDbContext(DbContextOptions<AppDbContext> options) : AppDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            foreach (var entity in mb.Model.GetEntityTypes())
            {
                if (entity.FindProperty("RowVersion") is not null)
                    mb.Entity(entity.ClrType).Property<byte[]>("RowVersion").HasDefaultValueSql("randomblob(8)");
            }
        }
    }
}
