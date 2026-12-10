using AsyncHypotheek.Domain.Entities;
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

            app.MapProjector<Guid, User>(x =>
            {
                x.ErrorTopic = "user-errors";
                x.EventsTopic = "user-events";
                x.StateTopic = "users";
            });

            group.MapGet(Realtime.Route, Realtime.Handle);
            group.MapPost(CreateUser.Route, CreateUser.Handle);

            return app;
        }
    }
}
