using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Features.Channels;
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
            app.MapChannelTopic<User>(StoreUsers.Topic);

            group.MapChannelRoute<User>("/stream");
            group.MapChannelRoute<User>("/stream/{userId}").WithFilter((context, user) =>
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
