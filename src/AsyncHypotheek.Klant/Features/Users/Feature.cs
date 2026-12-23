using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Features.Channels;
using AsyncHypotheek.Klant.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using MinimalKafka.Stream;

namespace AsyncHypotheek.Klant.Features.Users;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapUsers()
        {
            var group = app.MapGroup("/klant/api/users")
                .WithTags("Users");

            app.MapStream<Email, User>("users")
                .Into(async (c, _, v) =>
                {
                    var uow = c.RequestServices.GetRequiredService<IUnitOfWork>();
                    var repo = uow.GetRepository<User, Email>();
                    repo.Add(v);
                    await uow.SaveChangesAsync(c.CancellationToken);
                });

            app.MapChannelTopic<User>("users");

            group.MapGet(GetUser.Route, GetUser.HandleAsync)
                .Produces<User>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            group.MapChannelRoute<User>("/{userId}/realtime").WithFilter((c, u) =>
            {
                var email = c.GetRouteValue("userId")?.ToString();

                if (string.IsNullOrEmpty(email))
                {
                    throw new InvalidOperationException("UserId route value is missing.");
                }

                var routeUserId = Email.Create(email);
                return routeUserId.Equals(u.UserId);
            });

        }
    }
}
