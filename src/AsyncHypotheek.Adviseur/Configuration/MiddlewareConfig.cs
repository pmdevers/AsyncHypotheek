using AsyncHypotheek.Adviseur.Features.AntiForgery;
using AsyncHypotheek.Adviseur.Features.Auth;
using AsyncHypotheek.Adviseur.Features.Dossiers;
using AsyncHypotheek.Adviseur.Features.Hypotheekgevers;
using AsyncHypotheek.Adviseur.Features.Medewerkers;
using AsyncHypotheek.Adviseur.Features.Version;
using AsyncHypotheek.Shared.Features.UI;
using Scalar.AspNetCore;

namespace AsyncHypotheek.Adviseur.Configuration;

public static class MiddlewareConfig
{
    extension(WebApplication app)
    {
        public WebApplication UseAppMiddleware()
        {
            app.MapHealthChecks("/ready", new() { Predicate = _ => true });
            app.MapHealthChecks("/startup", new() { Predicate = _ => true });
            app.MapHealthChecks("/liveness", new() { Predicate = _ => true });

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.MapScalarApiReference("/openapi");
            }

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapAntiForgery();
            var api = app.MapApi();
            app.MapDossiers(api);
            app.MapHypotheekgevers(api);
            app.MapMedewerkers(api);
            app.MapVersion();
            app.MapUI("/adviseur");

            return app;
        }
    }
}
