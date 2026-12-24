using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Adviseur.Features.Profielen;

/// <summary>
/// <c>GET /api/adviseurs</c>: the Regiseur picker, listing the active Adviseur profiles (<c>adviseur_profielen</c>).
/// Not scoped to the current Adviseur.
/// </summary>
public static class ListAdviseurs
{
    public const string Route = "/";

    public static async Task<IResult> HandleAsync(
        [FromServices] AdviseurProfielen profielen,
        CancellationToken cancellationToken,
        [FromQuery] string? zoek = null)
        => TypedResults.Ok(await profielen.ZoekAsync(zoek, cancellationToken));
}

public static class Feature
{
    extension(WebApplication app)
    {
        /// <summary>Registers <c>GET /api/adviseurs</c> on the authenticated <c>/api</c> group (AdviseurProfielen is registered by AddDossiersFeature).</summary>
        public WebApplication MapAdviseurs(RouteGroupBuilder api)
        {
            api.MapGroup("adviseurs").WithTags("Adviseurs").MapGet(ListAdviseurs.Route, ListAdviseurs.HandleAsync);
            return app;
        }
    }
}
