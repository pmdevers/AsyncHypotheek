using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Infrastructure.Channels;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Features.Users;

public static class Consumer
{
    public const string Topic = "users";

    public static Task Handle([FromServices] EventChannel<User> stream,
        [FromValue] User user,
        CancellationToken cancellationToken)
    {
        return stream.PublishAsync(user, cancellationToken);
    }
}
