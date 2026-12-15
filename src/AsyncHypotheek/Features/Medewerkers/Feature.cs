using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Medewerkers;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapMedewerkers()
        {
            app.MapTopic(Consumer.Topic, Consumer.Handle);
            app.MapProjector<MedewerkerProjector>(x =>
            {
                x.EventsTopic = MedewerkerProjector.EventsTopic;
                x.StateTopic = MedewerkerProjector.StateTopic;
                x.ErrorTopic = MedewerkerProjector.ErrorTopic;
            });

            var group = app.MapGroup("/medewerkers")
                .WithTags("Medewerkers");

            group.MapGet(Realtime.Route, Realtime.Handle);
            group.MapGet(GetMedewerker.Route, GetMedewerker.HandleAsync);
            group.MapPost(CreateMedewerker.Route, CreateMedewerker.HandleAsync);
        }
    }
}
