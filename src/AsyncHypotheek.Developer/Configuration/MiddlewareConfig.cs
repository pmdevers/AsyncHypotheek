using AsyncHypotheek.Developer.Features.Developer;
using AsyncHypotheek.Shared.Features.UI;
using Scalar.AspNetCore;

namespace AsyncHypotheek.Developer.Configuration;

public static class MiddlewareConfig
{
    extension(WebApplication app)
    {
        public WebApplication UseAppMiddleware()
        {
            app.MapHealthChecks("/ready", new() { Predicate = _ => true });
            app.MapHealthChecks("/startup", new() { Predicate = _ => true });
            app.MapHealthChecks("/liveness", new() { Predicate = _ => true });

            if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
            {
                app.MapOpenApi();
                app.MapScalarApiReference("/openapi");
            }

            if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
            {
                app.MapDeveloper();
                app.MapUI("/developer");
            }
            return app;
        }
    }
}
