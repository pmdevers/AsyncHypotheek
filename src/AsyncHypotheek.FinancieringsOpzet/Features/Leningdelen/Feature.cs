using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapLeningdelen()
        {
            app.MapTopic(LeningdeelProjector.StateTopic, Realtime.ConsumeAsync);
            app.MapProjector<LeningdeelProjector>(options =>
            {
                options.EventsTopic = LeningdeelProjector.EventsTopic;
                options.StateTopic = LeningdeelProjector.StateTopic;
                options.ErrorTopic = LeningdeelProjector.ErrorTopic;
            });

            var group = app.MapGroup("/api/leningdelen").WithTags("Leningdelen");
            group.MapPost(CreateLeningdeel.Route, CreateLeningdeel.HandleAsync);
            group.MapGet(GetLeningdeel.Route, GetLeningdeel.HandleAsync);
            group.MapGet(Realtime.Route, Realtime.Handle);
            return app;
        }
    }
}
