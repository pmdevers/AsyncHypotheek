using MinimalKafka;
using MinimalKafka.Stream.Aggregate;
using System.Text.Json;

namespace AsyncHypotheek.Developer.Features.Developer;

public static class DeveloperWorkflowObserver
{
    public static Task HandleMedewerkerAsync(
        [MinimalKafka.Attributes.FromServices] DeveloperWorkflowService service,
        [MinimalKafka.Attributes.FromValue] MedewerkerCreated value,
        KafkaContext context, CancellationToken cancellationToken) =>
        service.ObserveAsync(context, "MedewerkerCreated", nameof(MedewerkerCreated),
            DeveloperWorkflowJson.Serialize(value), cancellationToken);

    public static async Task HandleUserAsync(
        [MinimalKafka.Attributes.FromServices] DeveloperWorkflowService service,
        KafkaContext context, CancellationToken cancellationToken)
    {
        if (!context.Headers.TryGetValue(AggregateHeaders.EventTypeHeaderName, out var eventType)) return;
        switch (eventType)
        {
            case nameof(UserInvited):
                var invite = await context.Deserialize<UserInvited>(cancellationToken);
                await service.ObserveAsync(context, "UserInvited", eventType, DeveloperWorkflowJson.Serialize(invite), cancellationToken);
                break;
            case nameof(UserCreated):
                var created = await context.Deserialize<UserCreated>(cancellationToken);
                await service.ObserveAsync(context, "UserCreated", eventType, DeveloperWorkflowJson.Serialize(created), cancellationToken);
                break;
        }
    }

    public static async Task HandleErrorAsync(
        [MinimalKafka.Attributes.FromServices] DeveloperWorkflowService service,
        KafkaContext context, CancellationToken cancellationToken)
    {
        if (!context.Headers.Contains("x-workflow-id")) return;
        var payload = await context.Deserialize<JsonElement>(cancellationToken);
        await service.ObserveAsync(context, "Error", "Error", payload.GetRawText(), cancellationToken);
    }
}

public sealed record UserInvited(string Token, DateTimeOffset ExpiresAt);
public sealed record UserCreated(Guid SubjectId, string Name, string? PasswordHash);
