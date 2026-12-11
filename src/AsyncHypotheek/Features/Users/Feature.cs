using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Users;

public static class Feature
{
    extension(WebApplication app)
    {

        public WebApplication MapUsers()
        {
            var group = app.MapGroup("/api/users")
                .WithTags("Users");

            app.MapTopic(Consumer.Topic, Consumer.Handle);

            app.MapProjector<UserProjector>(x =>
            {
                x.ErrorTopic = "user-errors";
                x.EventsTopic = "user-events";
                x.StateTopic = "users";
            });

            group.MapGet(Realtime.Route, Realtime.Handle);
            group.MapGet(GetUser.Route, GetUser.HandleAsync);

            group.MapPost(ChangeUsername.Route, ChangeUsername.HandleAsync);
            group.MapPost(CreateUser.Route, CreateUser.HandleAsync);

            return app;
        }
    }
}
