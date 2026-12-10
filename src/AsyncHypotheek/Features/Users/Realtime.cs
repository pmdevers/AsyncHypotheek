using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Features.Users;

public static class Realtime
{
    public const string Route = "/realtime";

    public static IResult Handle(
        [FromServices] EventChannel<User> stream, CancellationToken cancellationToken)
    {
        return Results.ServerSentEvents(
            stream.Subscribe(cancellationToken),
            eventType: "users");
    }
}
