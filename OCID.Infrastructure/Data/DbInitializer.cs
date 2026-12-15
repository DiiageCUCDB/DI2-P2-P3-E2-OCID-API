using System.Security.Cryptography;
using Bogus;
using Microsoft.EntityFrameworkCore;
using OCID.Infrastructure.Entities;

namespace OCID.Infrastructure.Data;

/// <summary>
/// Remplit la base avec des données de référence (scopes, rôles), l'application configurée et,
/// en développement, de fausses données réalistes générées par Bogus.
/// Idempotent : ajoute les scopes de référence manquants et ne duplique pas les autres données.
/// </summary>
public static class DbInitializer
{
    private const string DevPassword = "Password123!";
    private const string DevClientSecret = "dev-secret";

    private static readonly (string Name, string Description)[] ScopeCatalog =
    [
        ("openid",         "Connexion OpenID Connect"),
        ("profile",        "Informations de profil"),
        ("email",          "Adresse e-mail"),
        ("offline_access", "Refresh tokens"),
        ("users:read",     "Lire les utilisateurs"),
        ("users:write",    "Créer et modifier les utilisateurs"),
        ("roles:read",     "Lire les rôles"),
        ("roles:write",    "Créer et modifier les rôles"),
        ("apps:read",      "Lire les applications"),
        ("apps:write",     "Créer et modifier les applications"),
        ("logs:read",      "Lire le journal d'audit"),
        ("admin:read",     "Lire les ressources d'administration"),
        ("admin:write",    "Créer et modifier les ressources d'administration"),
        ("admin:delete",   "Supprimer les ressources d'administration"),
        ("account:read",   "Lire les informations du compte"),
    ];

    private static readonly string[] ConfiguredApplicationScopes =
        ["admin:read", "admin:write", "admin:delete", "account:read"];

    private static readonly (string Name, string Description, string[] Scopes)[] RoleCatalog =
    [
        ("user", "Compte standard",
            new[] { "openid", "profile", "email" }),
        ("support", "Support : lecture des utilisateurs et du journal",
            new[] { "openid", "profile", "email", "users:read", "logs:read" }),
        ("admin", "Administration",
            new[] { "openid", "profile", "email", "users:read", "users:write",
                    "roles:read", "roles:write", "apps:read", "logs:read" }),
    ];

    /// <summary>
    /// Remplit la base (les migrations sont appliquées avant, dans <c>Program.cs</c>).
    /// </summary>
    /// <param name="db">Contexte de la base à initialiser.</param>
    /// <param name="hashPassword">Fonction de hachage de mots de passe du projet (PBKDF2, etc.).</param>
    /// <param name="overlordEmail">E-mail de l'overlord (config / user-secrets). Ignoré si vide.</param>
    /// <param name="overlordPassword">Mot de passe de l'overlord (config / user-secrets). Ignoré si vide.</param>
    /// <param name="application">
    /// Application OIDC à créer au démarrage (section <c>Seed:Application</c>).
    /// Ignorée si absente ou si son nom existe déjà (une application existante n'est jamais modifiée).
    /// </param>
    /// <param name="includeFakeData">
    /// <c>true</c> en développement : ajoute de faux utilisateurs et applications.
    /// <c>false</c> en production : seulement les données de référence, l'application configurée et l'overlord
    /// éventuel.
    /// </param>
    /// <remarks>
    /// Graine fixe (42) : les noms, e-mails et attributions de rôles sont identiques à chaque exécution.
    /// </remarks>
    public static async Task SeedAsync(
        AppDbContext db,
        Func<string, string> hashPassword,
        string? overlordEmail = null,
        string? overlordPassword = null,
        SeedApplicationOptions? application = null,
        bool includeFakeData = true)
    {
        Randomizer.Seed = new Random(42);

        await SeedReferenceDataAsync(db);
        var overlord = await SeedOverlordAsync(db, hashPassword, overlordEmail, overlordPassword);
        await SeedConfiguredApplicationAsync(db, hashPassword, application);

        if (includeFakeData)
            await SeedFakeDataAsync(db, hashPassword, overlord);
    }

    /// <summary>Catalogue de scopes, rôles et scopes de chaque rôle.</summary>
    private static async Task SeedReferenceDataAsync(AppDbContext db)
    {
        var existingScopeNames = await db.Scopes
            .Select(scope => scope.Name)
            .ToHashSetAsync();
        var missingScopes = ScopeCatalog
            .Where(scope => !existingScopeNames.Contains(scope.Name))
            .Select(scope => new Scope { Name = scope.Name, Description = scope.Description })
            .ToList();

        if (missingScopes.Count > 0)
        {
            db.Scopes.AddRange(missingScopes);
            await db.SaveChangesAsync();
        }

        if (await db.Roles.AnyAsync()) return;

        var scopes = await db.Scopes.ToDictionaryAsync(scope => scope.Name);

        var roles = RoleCatalog
            .Select(r => new Role
            {
                Name = r.Name,
                Description = r.Description,
                RoleScopes = r.Scopes
                    .Select(name => new RoleScope { Scope = scopes[name] })
                    .ToList(),
            })
            .ToList();

        db.Roles.AddRange(roles);
        await db.SaveChangesAsync();
    }

    /// <summary>Crée l'unique overlord à partir de la configuration (jamais en dur dans le code).</summary>
    private static async Task<User?> SeedOverlordAsync(
        AppDbContext db, Func<string, string> hashPassword, string? email, string? password)
    {
        var existing = await db.Users.FirstOrDefaultAsync();
        if (existing is not null) return existing;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return null;

        var overlord = new User
        {
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = hashPassword(password),
        };

        db.Users.Add(overlord);
        await db.SaveChangesAsync();
        return overlord;
    }

    /// <summary>Faux utilisateurs (rôles + scopes additionnels) et applications de test.</summary>
    private static async Task SeedFakeDataAsync(
        AppDbContext db, Func<string, string> hashPassword, User? overlord)
    {
        if (await db.Users.AnyAsync()) return;

        var roles = await db.Roles.ToDictionaryAsync(r => r.Name);
        var scopes = await db.Scopes.ToDictionaryAsync(s => s.Name);

        // Haché une seule fois : PBKDF2 est volontairement lent, inutile de le répéter 30 fois.
        var passwordHash = hashPassword(DevPassword);

        var faker = new Faker("fr");

        var userFaker = new Faker<User>("fr")
            .UseSeed(42)
            .RuleFor(u => u.Id, f => f.Random.Guid())
            .RuleFor(u => u.Email, f => f.Internet
                .Email(f.Name.FirstName(), f.Name.LastName(), "example.com", f.IndexFaker.ToString())
                .ToLowerInvariant())
            .RuleFor(u => u.PasswordHash, _ => passwordHash)
            .RuleFor(u => u.CreatedAt, f => Utc(f.Date.Past(1)))
            .RuleFor(u => u.UpdatedAt, (_, u) => u.CreatedAt);

        var users = userFaker.Generate(30);

        for (var i = 0; i < users.Count; i++)
        {
            var user = users[i];
            var roleName = i < 2 ? "admin" : i < 6 ? "support" : "user";
            user.UserRoles.Add(new UserRole { Role = roles[roleName] });

            // ~25 % des comptes standard reçoivent un scope additionnel (parfois temporaire)
            if (roleName == "user" && faker.Random.Bool(0.25f))
            {
                user.UserScopes.Add(new UserScope
                {
                    Scope = scopes[faker.PickRandom("users:read", "logs:read", "apps:read")],
                    GrantedById = overlord?.Id,
                });
            }
        }

        // Secret commun à toutes les applications confidentielles de dev
        var secretHash = hashPassword(DevClientSecret);

        Application App(string name, string clientId, bool firstParty, bool confidential,
                        string redirectUri, params string[] scopeNames) => new()
        {
            Name = name,
            ClientId = clientId,
            IsFirstParty = firstParty,
            ClientSecretHash = confidential ? secretHash : null, // null = client public (PKCE)
            AllowedScopes = scopeNames
                .Select(n => new ApplicationScope { Scope = scopes[n] })
                .ToList(),
            RedirectUris = [new ApplicationRedirectUri { Uri = redirectUri }],
        };

        var apps = new List<Application>
        {
            App("Admin Dashboard", "admin-dashboard", firstParty: true, confidential: true,
                "https://localhost:5173/callback", scopes.Keys.ToArray()),
            App("Internal CRM", "internal-crm", firstParty: true, confidential: true,
                "https://crm.localhost/callback",
                "openid", "profile", "email", "offline_access", "users:read"),
            App("Public Demo App", "public-demo", firstParty: false, confidential: false,
                "http://localhost:3000/callback",
                "openid", "profile", "email"),
        };

        db.Users.AddRange(users);
        db.Applications.AddRange(apps);
        await db.SaveChangesAsync();
    }

    /// <summary>Crée l'application définie dans la configuration (jamais de secret en dur dans le code).</summary>
    private static async Task SeedConfiguredApplicationAsync(
        AppDbContext db, Func<string, string> hashPassword, SeedApplicationOptions? options)
    {
        if (options is null || string.IsNullOrWhiteSpace(options.Name)) return;

        var name = options.Name.Trim();
        if (await db.Applications.AnyAsync(application => application.Name == name)) return;

        var scopes = await db.Scopes.Where(scope => ConfiguredApplicationScopes.Contains(scope.Name)).ToListAsync();

        // Garde-fou si le catalogue de scopes ne contient pas une autorisation attendue.
        var unknown = ConfiguredApplicationScopes.Except(scopes.Select(scope => scope.Name), StringComparer.Ordinal).ToList();
        if (unknown.Count > 0)
            throw new InvalidOperationException(
                $"Scopes inconnus pour l'application configurée : {string.Join(", ", unknown)}");

        db.Applications.Add(new Application
        {
            Name = name,
            ClientId = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16)),
            // Pas de secret = client public (PKCE uniquement)
            ClientSecretHash = string.IsNullOrWhiteSpace(options.ClientSecret)
                ? null
                : hashPassword(options.ClientSecret),
            AllowedScopes = scopes.Select(s => new ApplicationScope { Scope = s }).ToList(),
            RedirectUris = (options.RedirectUris ?? [])
                .Where(uri => !string.IsNullOrWhiteSpace(uri))
                .Select(uri => uri.Trim())
                .Distinct(StringComparer.Ordinal)
                .Select(uri => new ApplicationRedirectUri { Uri = uri })
                .ToList(),
        });

        await db.SaveChangesAsync();
    }

    private static DateTimeOffset Utc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}

/// <summary>
/// Application OIDC à créer au démarrage, liée à la section de configuration <c>Seed:Application</c>.
/// </summary>
public sealed class SeedApplicationOptions
{
    public string Name { get; set; } = "";

    /// <summary>Secret en clair (user-secrets / variable d'environnement), haché avant stockage. Vide = client public.</summary>
    public string? ClientSecret { get; set; }

    public string[] RedirectUris { get; set; } = [];
}