using MinimalKafka;

namespace AsyncHypotheek.Features.Events;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapEvents()
        {
            app.MapTopic(MortgageEvents.Topic, MortgageEvents.Handle);

            app.MapGet(MortgageEvents.Route, MortgageEvents.ServerSentEvents)
                .WithName("StreamMortgageEvents")
                .WithSummary("Stream live mortgage events")
                .WithDescription("Streams live JSON events from Kafka. Events are not replayed. Development/testing only; no authentication.")
                .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
                .Produces(StatusCodes.Status503ServiceUnavailable);

            return app;
        }
    }
}
