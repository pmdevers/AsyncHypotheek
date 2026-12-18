using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Financiering;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapFinancieringen()
        {
            app.MapTopic(Consumer.Topic, Consumer.Handle);
            app.MapProjector<FinancieringProjector>(x =>
            {
                x.EventsTopic = FinancieringProjector.EventsTopic;
                x.StateTopic = FinancieringProjector.StateTopic;
                x.ErrorTopic = FinancieringProjector.ErrorTopic;
            });

            var group = app.MapGroup("/api/financiering")
                .WithTags("Financiering");

            group.MapGet(Realtime.Route, Realtime.Handle);
            group.MapGet(GetFinanciering.Route, GetFinanciering.HandleAsync);
            group.MapPost(CreateFinanciering.Route, CreateFinanciering.HandleAsync);
            return app;
        }
    }
}
