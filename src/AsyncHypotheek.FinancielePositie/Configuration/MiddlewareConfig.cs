using AsyncHypotheek.FinancielePositie.Features.Financieringen;
using Scalar.AspNetCore;

namespace AsyncHypotheek.FinancielePositie.Configuration;

public static class MiddlewareConfig
{
    extension(WebApplication app)
    {
        public WebApplication UseAppMiddleware()
        {
            if (app.Configuration.GetValue<bool>("Aanvragen:Enabled"))
                app.MapFinancieringen();

            app.MapHealthChecks("/ready", new() { Predicate = _ => true });
            app.MapHealthChecks("/startup", new() { Predicate = _ => true });
            app.MapHealthChecks("/liveness", new() { Predicate = _ => true });

            if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
            {
                app.MapOpenApi();
                app.MapScalarApiReference("/openapi");
            }

            return app;
        }
    }
}
