using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Hypotheekgevers;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapHypotheekgevers()
        {
            app.MapTopic(Consumer.Topic, Consumer.Handle);
            app.MapTopic(LinkConsumer.Topic, LinkConsumer.Handle);
            app.MapProjector<HypotheekgeverProjector>(x =>
            {
                x.EventsTopic = HypotheekgeverProjector.EventsTopic;
                x.StateTopic = HypotheekgeverProjector.StateTopic;
                x.ErrorTopic = HypotheekgeverProjector.ErrorTopic;
            });

            var group = app.MapGroup("/hypotheekgevers")
                .WithTags("Hypotheekgevers");

            group.MapGet(Realtime.Route, Realtime.Handle);
            group.MapGet(GetHypotheekgever.Route, GetHypotheekgever.HandleAsync);
            group.MapPost(CreateHypotheekgever.Route, CreateHypotheekgever.HandleAsync);
        }
    }
}
