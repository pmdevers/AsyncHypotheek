using AsyncHypotheek.Security.Features.Auth;
using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Security.Features.Users;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapUsers()
        {
            app.MapTopic(ProvisionAdviseur.Topic, ProvisionAdviseur.HandleAsync);
            app.MapProjector<UserProjector>(x =>
            {
                x.ErrorTopic = "user-errors";
                x.EventsTopic = "user-events";
                x.StateTopic = "users";
            });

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
