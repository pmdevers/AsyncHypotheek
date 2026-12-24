using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Security.Features.Users;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapUsers()
        {
            app.MapTopic(UserProjector.StateTopic, PublishUserRollen.HandleAsync);
            app.MapTopic(GebruikerTopics.HypotheekgeverUitnodigingen, InviteHypotheekgever.HandleAsync);
            app.MapProjector<UserProjector>(x =>
            {
                x.ErrorTopic = "user-errors";
                x.EventsTopic = "user-events";
                x.StateTopic = "users";
            });

            // Beheerder-only role management; the filter authenticates and authorizes every route.
            var gebruikers = app.MapGroup("/auth/gebruikers").WithTags("Gebruikers")
                .AddEndpointFilter<RequireBeheerder>();
            gebruikers.MapGet(ListGebruikers.Route, ListGebruikers.HandleAsync);
            gebruikers.MapPost(CreateGebruiker.Route, CreateGebruiker.HandleAsync)
                .AddEndpointFilter<RequireAntiforgery>();
            gebruikers.MapPost(ReissueInvite.Route, ReissueInvite.HandleAsync)
                .AddEndpointFilter<RequireAntiforgery>();
            gebruikers.MapPut(ChangeRollen.RolRoute, ChangeRollen.AssignAsync)
                .AddEndpointFilter<RequireAntiforgery>();
            gebruikers.MapDelete(ChangeRollen.RolRoute, ChangeRollen.RemoveAsync)
                .AddEndpointFilter<RequireAntiforgery>();
            gebruikers.MapPost(ChangeRollen.DeactivateRoute, ChangeRollen.DeactivateAsync)
                .AddEndpointFilter<RequireAntiforgery>();
            gebruikers.MapPost(ChangeRollen.ReactivateRoute, ChangeRollen.ReactivateAsync)
                .AddEndpointFilter<RequireAntiforgery>();

            if (app.Environment.IsDevelopment())
            {
                app.MapPost(CreateDevelopmentAdviseur.Route, CreateDevelopmentAdviseur.HandleAsync)
                    .WithTags("Development")
                    .AddEndpointFilter<RequireAntiforgery>();
            }

            return app;
        }
    }
}
