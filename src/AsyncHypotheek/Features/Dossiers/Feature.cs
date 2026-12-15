using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Dossiers;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapDossiers()
        {
            var group = app.MapGroup("/api/dossiers")
                .WithTags("Dossier");

            app.MapTopic(Realtime.Topic, Realtime.ConsumeAsync);
            app.MapProjector<DossierProjector>(x =>
            {
                x.ErrorTopic = DossierProjector.ErrorTopic;
                x.EventsTopic = DossierProjector.EventsTopic;
                x.StateTopic = DossierProjector.StateTopic;
            });

            group.MapGet(Realtime.Route, Realtime.HandleAsync);
            group.MapGet(GetDossier.Route, GetDossier.HandleAsync);
            group.MapPost(CreateDossier.Route, CreateDossier.HandleAsync);
            group.MapPost(WijzigenRegiseur.Route, WijzigenRegiseur.HandleAsync);
            group.MapPost(FinancieringToevoegen.Route, FinancieringToevoegen.HandleAsync);
            group.MapPost(OfferteAanvragen.Route, OfferteAanvragen.HandleAsync);
            return app;
        }
    }
}
