namespace AsyncHypotheek.Security.Features.Auth;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapAuth()
        {
            // Everything the browser reaches through the gateway lives under /auth.
            var group = app.MapGroup("/auth").WithTags("Auth");
            group.MapGet(GetAntiforgeryToken.Route, GetAntiforgeryToken.Handle);
            group.MapGet(Me.Route, Me.HandleAsync);
            group.MapPost(Login.Route, Login.HandleAsync).AddEndpointFilter<RequireAntiforgery>();
            group.MapPost(SetPassword.Route, SetPassword.HandleAsync).AddEndpointFilter<RequireAntiforgery>();
            group.MapPost(Logout.Route, Logout.HandleAsync).AddEndpointFilter<RequireAntiforgery>();
            group.MapPost(Refresh.Route, Refresh.HandleAsync).AddEndpointFilter<RequireAntiforgery>();

            app.MapGet(GetJwks.Route, GetJwks.HandleAsync).WithTags("Auth");
            return app;
        }
    }
}
