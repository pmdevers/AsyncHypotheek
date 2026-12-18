using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Infrastructure.Channels;
using MinimalKafka;

namespace AsyncHypotheek.Adviseur.Features.Users;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapUsers()
        {
            var group = app.MapGroup("/api/users")
                .WithTags("Users");

            app.MapTopic(StoreUsers.Topic, StoreUsers.HandleAsync);
            app.MapEventChannelTopic<User>(StoreUsers.Topic);

            group.MapEventChannelRoute<User>("/stream");
            group.MapEventChannelRoute<User>("/stream/{userId}", (context, user) =>
            {
                var userId = context.Request.RouteValues["userId"]?.ToString();
                return userId != null && user.UserId == userId;
            });


            group.MapPost(CreateUser.Route, CreateUser.HandleAsync);

            group.MapGet(GetUsers.Route, GetUsers.HandleAsync);

            group.MapPost(ChangeUsername.Route, ChangeUsername.HandleAsync);

        }
    }
}
