using AsyncHypotheek.Shared.Contracts.Aanvragen;
using MinimalKafka;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Adviseur.Features.Dossiers;

public static class Feature
{
    public const string DossiersTopic = AanvraagTopics.Dossiers;
    public const string MedewerkersTopic = "medewerkers";
    public const string HypotheekgeversTopic = "hypotheekgevers";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddDossiersFeature()
        {
            services.AddScoped<DossierReadModel>();
            services.AddScoped<DossierQueries>();
            services.AddScoped<DossierVerzoeken>();
            services.AddScoped<DossierUitkomsten>();
            services.AddSingleton<DossierPublisher>();
            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>Registers the state-topic consumers and the <c>/api/dossiers</c> routes on the authenticated <c>/api</c> group.</summary>
        public WebApplication MapDossiers(RouteGroupBuilder api)
        {
            app.MapTopic(DossiersTopic, ConsumeDossier);
            app.MapTopic(MedewerkersTopic, ConsumeMedewerker);
            app.MapTopic(HypotheekgeversTopic, ConsumeHypotheekgever);

            var group = api.MapGroup("dossiers").WithTags("Dossiers");
            group.MapGet(ListDossiers.Route, ListDossiers.HandleAsync);
            group.MapGet(StreamDossiers.Route, StreamDossiers.HandleAsync);
            group.MapGet(GetDossier.Route, GetDossier.HandleAsync);
            if (app.Configuration.GetValue<bool>(DossierVerzoeken.EnabledKey))
            {
                group.MapPost(CreateDossier.Route, DossierVerzoeken.Aanmaken);
                group.MapPost(ReassignDossier.Route, DossierVerzoeken.RegisseurWijzigen);
                group.MapPost(DossierVerzoeken.KoppelRoute, DossierVerzoeken.FinancieringKoppelen);
                group.MapPost(DossierVerzoeken.OfferteRoute, DossierVerzoeken.OfferteAanvragen);
                group.MapPost(DossierVerzoeken.VoorbereidRoute, DossierVerzoeken.FinancieringVoorbereiden);
                group.MapGet(DossierVerzoeken.BeschikbaarRoute, () => TypedResults.Ok(new { enabled = true }));
                group.MapGet(DossierUitkomsten.Route, DossierUitkomsten.GetAsync);
                app.MapTopic(AanvraagTopics.Uitkomsten, DossierUitkomsten.Consume);
            }
            else
            {
                group.MapPost(CreateDossier.Route, CreateDossier.HandleAsync);
                group.MapPost(ReassignDossier.Route, ReassignDossier.HandleAsync);
            }
            return app;
        }
    }

    public static Task ConsumeDossier(
        [MinimalKafka.Attributes.FromServices] DossierReadModel readModel,
        [FromValue] DossierState state,
        CancellationToken cancellationToken)
        => readModel.UpsertDossierAsync(state, cancellationToken);

    public static Task ConsumeMedewerker(
        [MinimalKafka.Attributes.FromServices] DossierReadModel readModel,
        [FromValue] MedewerkerState state,
        CancellationToken cancellationToken)
        => readModel.UpsertMedewerkerAsync(state, cancellationToken);

    public static Task ConsumeHypotheekgever(
        [MinimalKafka.Attributes.FromServices] DossierReadModel readModel,
        [FromValue] HypotheekgeverState state,
        CancellationToken cancellationToken)
        => readModel.UpsertHypotheekgeverAsync(state, cancellationToken);
}
