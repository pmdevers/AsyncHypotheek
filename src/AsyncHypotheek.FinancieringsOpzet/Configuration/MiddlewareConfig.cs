using AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;
using Scalar.AspNetCore;

namespace AsyncHypotheek.FinancieringsOpzet.Configuration;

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

            app.MapLeningdelen();
            return app;
        }
    }
}
