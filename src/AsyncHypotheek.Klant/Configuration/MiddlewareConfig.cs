using AsyncHypotheek.Features.AntiForgery;
using AsyncHypotheek.Klant.Features.Profielen;
using AsyncHypotheek.Shared.Features.UI;
using Scalar.AspNetCore;

namespace AsyncHypotheek.Klant.Configuration;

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

            app.MapAntiForgery("/klant");
            app.MapProfielen();
            app.MapUI("/klant");

            return app;
        }
    }
}
