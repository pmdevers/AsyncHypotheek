using AsyncHypotheek.Features.AntiForgery;
using AsyncHypotheek.Features.Documents;
using AsyncHypotheek.Features.Dossiers;
using AsyncHypotheek.Features.Financieringen;
using AsyncHypotheek.Features.Hypotheekgevers;
using AsyncHypotheek.Features.Medewerkers;
using AsyncHypotheek.Features.UI;
using AsyncHypotheek.Features.Users;
using Scalar.AspNetCore;

namespace AsyncHypotheek.Configuration;

public static class HostEnvironmentExtensions
{
    public static bool IsTesting(this IHostEnvironment env)
    {
        return env.IsEnvironment("testing") || env.IsEnvironment("Testing");
    }
}

public static class MiddlewareConfig
{
    extension(WebApplication app)
    {
        public WebApplication UseAppMiddleware()
        {
            // Configure the HTTP request pipeline.
            app.MapHealthChecks("/ready", new() { Predicate = _ => true });
            app.MapHealthChecks("/startup", new() { Predicate = _ => true });
            app.MapHealthChecks("/liveness", new() { Predicate = _ => true });

            if (app.Environment.IsDevelopment() || app.Environment.IsTesting())
            {
                app.MapOpenApi();
                app.MapScalarApiReference("/openapi");
            }

            app.MapAntiForgery();
            app.MapDossiers();
            app.MapUsers();
            app.MapDocuments();
            app.MapMedewerkers();
            app.MapHypotheekgevers();
            app.MapFinancieringen();
            app.MapUI();

            return app;
        }
    }
}
