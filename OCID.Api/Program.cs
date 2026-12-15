using Microsoft.EntityFrameworkCore;
using OCID.Api.Extensions;
using Microsoft.OpenApi;
using OCID.Api.Middleware;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Security;
using Scalar.AspNetCore;

try
{
    // .env : chargé dans tous les environnements, AVANT CreateBuilder (le builder lit les variables à sa création).
    // NoClobber : une variable déjà définie sur l'hôte / le conteneur (env_file, Azure...) l'emporte sur le fichier.
    // TraversePath : cherche le .env en remontant les dossiers (OCID.Api/ -> racine du dépôt).
    try
    {
        DotNetEnv.Env.NoClobber().TraversePath().Load();
    }
    catch (FileNotFoundException)
    {
        // Pas de .env (ex. image Docker) : on utilise uniquement les variables d'environnement de l'hôte.
    }

    var builder = WebApplication.CreateBuilder(args);

    // CORS : origines autorisées lues depuis la configuration (séparées par des virgules),
    // ex. Cors__AllowedOrigins=http://localhost:3000,http://localhost:5173
    const string CorsPolicyName = "Frontend";
    var allowedOrigins = (builder.Configuration["Cors:AllowedOrigins"]
                          ?? "http://localhost:3000,http://localhost:5173")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    builder.Services.AddCors(options =>
    {
        options.AddPolicy(CorsPolicyName, policy =>
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials());
    });

    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy
                    .SnakeCaseUpper));
        });
    builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddOpenApiWithQueryVerb();
    builder.Services.AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Servers =
            [
                new OpenApiServer { Url = "/" },
                new OpenApiServer
                {
                    Url = "https://func-caltech-auth-dev-idj-f5buc4aqajh6d7dx.francecentral-01.azurewebsites.net/"
                }
            ];
            return Task.CompletedTask;
        });
    });
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "OCID API",
            Version = "v1",
        });
        options.CustomSchemaIds(type => type.FullName);

        // Commentaires XML (///) des projets Api, Application et Domain affichés dans Swagger
        foreach (var assembly in new[] { "OCID.Api", "OCID.Application", "OCID.Domain" })
        {
            var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{assembly}.xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
        }
    });

    // Extensions
    builder.Services.AddDatabase(builder.Configuration);
    builder.Services.AddExternalAuthentication(builder.Configuration, builder.Environment);
    builder.Services.AddPasskeys(builder.Configuration);
    builder.Services.AddInfraServices();
    builder.Services.AddAppServices();
    builder.Services.AddRedisClient(builder.Configuration);
    builder.Services.AddRateLimiting(builder.Configuration);
    builder.Services.AddHealthChecks();

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var seedApp = config.GetSection("Seed:Application").Get<SeedApplicationOptions>();

        // Create/update the schema first, in every environment
        var strategy = context.Database.CreateExecutionStrategy();
await strategy.ExecuteAsync(() => context.Database.MigrateAsync());

        // Scopes, roles, overlord and the configured application run everywhere (idempotent).
        // Fake users and apps only run with --seed.
        await DbInitializer.SeedAsync(
            context,
            PasswordHasher.Hash,
            config["Seed:OverlordEmail"],
            config["Seed:OverlordPassword"],
            seedApp,
            includeFakeData: args.Contains("--seed"));
    }

    // Docs (non-prod only)
    if (!app.Environment.IsProduction())
    {
        app.MapOpenApi();

        app.MapScalarApiReference();

        app.MapGet("/", () => Results.Redirect("/scalar/v1"));
    }

    app.MapHealthChecks("/health");

    // En développement le front appelle l'API en http://localhost : une redirection vers https
    // casserait le préflight CORS et le cookie de session SameSite=Lax.
    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    // Après le routage (implicite) et AVANT l'authentification/autorisation :
    // c'est ce middleware qui répond aux requêtes préflight OPTIONS.
    app.UseCors(CorsPolicyName);

    app.UseMiddleware<RateLimitingMiddleware>();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine(ex);
    throw;
}

/// <summary>
/// Point d'entrée de l'API OCID (hébergement minimal ASP.NET Core).
/// </summary>
/// <remarks>
/// La déclaration <c>partial</c> rend la classe <c>Program</c> visible des projets de test d'intégration (<c>WebApplicationFactory&lt;Program&gt;</c>).
/// <para>Configuration du pipeline, dans l'ordre :</para>
/// <list type="number">
/// <item><description>Chargement du fichier <c>.env</c> (DotNetEnv) dans tous les environnements, avant la création du builder ; les variables déjà définies sur l'hôte restent prioritaires. Un <c>.env</c> absent est ignoré.</description></item>
/// <item><description>Politique CORS <c>Frontend</c> : origines autorisées lues dans <c>Cors:AllowedOrigins</c> (liste séparée par des virgules, <c>localhost:3000</c> et <c>localhost:5173</c> par défaut).</description></item>
/// <item><description>Contrôleurs avec sérialisation JSON des énumérations en majuscules snake_case (<c>HOST</c>, <c>CRITICAL</c>...).</description></item>
/// <item><description>OpenAPI et Scalar (<c>/scalar/v1</c>), exposés hors production uniquement ; la racine <c>/</c> redirige vers Scalar.</description></item>
/// <item><description>Base de données (<see cref="OCID.Api.Extensions.DatabaseExtensions"/>) et services applicatifs (<see cref="OCID.Api.Extensions.AppServicesExtensions"/>).</description></item>
/// <item><description>Migrations EF Core appliquées au démarrage, puis insertion idempotente des scopes, rôles, de l'overlord (<c>Seed:OverlordEmail</c> / <c>Seed:OverlordPassword</c>) et de l'application configurée (<c>Seed:Application</c>) ; données factices avec l'argument <c>--seed</c>.</description></item>
/// <item><description>Sonde de santé sur <c>/health</c>, redirection HTTPS, CORS, authentification et autorisation, puis routage des contrôleurs.</description></item>
/// </list>
/// Toute exception levée au démarrage est écrite sur la console avant d'être relancée.
/// </remarks>
public partial class Program;