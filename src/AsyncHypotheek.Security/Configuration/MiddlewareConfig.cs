using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Shared.Features.UI;
using Scalar.AspNetCore;

namespace AsyncHypotheek.Security.Configuration;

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

            app.UseAntiforgery();
            app.MapAuth();
            app.MapUsers();
            app.MapUI("/beheer");

            return app;
        }
    }
}
