namespace AsyncHypotheek.Adviseur.Features.Version;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapVersion()
        {
            app.MapGet("/version", () => Results.Ok(new { Version = typeof(Feature).Assembly.GetName().Version?.ToString() ?? "unknown" }));
        }
    }
}
