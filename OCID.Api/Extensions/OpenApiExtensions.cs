using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;

namespace OCID.Api.Extensions;

/// <summary>
/// Documente les routes <c>QUERY</c> dans le document OpenAPI lu par Scalar.
/// </summary>
/// <remarks>
/// Le générateur OpenAPI d'ASP.NET Core ignore les verbes qu'il ne connaît pas : sans ceci, une action
/// <c>[AcceptVerbs("QUERY")]</c> disparaît de la doc. L'action est donc décrite comme un <c>POST</c>
/// (pour obtenir corps, réponses et commentaires XML), puis l'opération est replacée sous <c>query</c>
/// (verbe d'OpenAPI 3.2, affiché par Scalar).
/// </remarks>
public static class OpenApiExtensions
{
    private const string QueryVerb = "QUERY";
    private static readonly HttpMethod Query = new(QueryVerb);

    public static IServiceCollection AddOpenApiWithQueryVerb(this IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Transient<IApiDescriptionProvider, QueryAsPostProvider>());

        // shortcut: une route QUERY et une route POST sur le même chemin entreraient en collision dans la doc ; aucune aujourd'hui
        return services.AddOpenApi(options => options.AddDocumentTransformer((document, context, _) =>
        {
            var queryPaths = context.DescriptionGroups
                .SelectMany(g => g.Items)
                .Where(d => d.Properties.ContainsKey(QueryVerb))
                .Select(d => StripConstraints(d.RelativePath ?? ""))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var (path, item) in document.Paths)
            {
                if (!queryPaths.Contains(path.TrimStart('/'))
                    || item is not OpenApiPathItem { Operations: { } operations }
                    || !operations.Remove(HttpMethod.Post, out var operation))
                    continue;

                operations[Query] = operation;
            }

            return Task.CompletedTask;
        }));
    }

    // "api/x/{id:guid}" -> "api/x/{id}", forme des chemins du document OpenAPI
    private static string StripConstraints(string path) =>
        System.Text.RegularExpressions.Regex.Replace(path, @"\{([^}:?=]+)[^}]*\}", "{$1}");

    /// <summary>Présente les actions <c>QUERY</c> comme des <c>POST</c> au générateur OpenAPI, en les marquant.</summary>
    private sealed class QueryAsPostProvider : IApiDescriptionProvider
    {
        // Après le fournisseur par défaut d'ASP.NET Core (Order = -1000), qui crée les descriptions
        public int Order => 0;

        public void OnProvidersExecuting(ApiDescriptionProviderContext context)
        {
        }

        public void OnProvidersExecuted(ApiDescriptionProviderContext context)
        {
            foreach (var description in context.Results)
            {
                if (!string.Equals(description.HttpMethod, QueryVerb, StringComparison.OrdinalIgnoreCase))
                    continue;

                description.HttpMethod = HttpMethods.Post;
                description.Properties[QueryVerb] = true;
            }
        }
    }
}
