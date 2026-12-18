using AsyncHypotheek.Adviseur.Features.AntiForgery;
using AsyncHypotheek.Adviseur.Features.Users;
using AsyncHypotheek.Adviseur.Features.Version;
using Scalar.AspNetCore;

namespace AsyncHypotheek.Acceptant.Configuration;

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

            app.MapAntiForgery();
            app.MapVersion();
            app.MapUsers();

            return app;
        }
    }
}
