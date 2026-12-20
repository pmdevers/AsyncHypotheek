---
name: add-feature
description: Voegt een nieuwe feature (vertical slice) toe aan een bestaand AsyncHypotheek-domeinproject, zoals Financieringen of Users. Gebruik dit voor nieuwe HTTP-routes (create/get/realtime SSE), een Kafka aggregate projector, een state-consumer, topics, EF-configuratie en de bijbehorende FlowChart-documentatie.
---

# Nieuwe feature toevoegen

Een feature is een map `Features\<Feature>\` in een domeinproject met één
`Feature.cs` die alles registreert. Referenties:

- Volledig (create, get, realtime, consumer, projector):
  `src\AsyncHypotheek\Features\Financieringen\`
- Alleen projector: `src\AsyncHypotheek.Security\Features\Users\`
- Alleen lezen uit een state-topic: `src\AsyncHypotheek.Klant\Features\Users\`

Vervang `<Feature>` (meervoud, PascalCase, bijv. `Inkomens`), `<Entity>`
(enkelvoud, bijv. `Inkomen`), `<entity>` (lowercase, bijv. `inkomen`) en `<Project>`
(bijv. `FinancielePositie`).

## Vooraf bevestigen

Vraag de gebruiker (een vraag tegelijk) wat nodig is als dat niet duidelijk is:

1. In welk project komt de feature?
2. Welke onderdelen: HTTP create, HTTP get, realtime SSE, projector, state-consumer?
3. Welke events en welke velden heeft de entiteit? Wat is de sleutel (ID-type)?
4. Wordt de entiteit in PostgreSQL opgeslagen (EF-configuratie, repository)? Zo ja:
   migraties horen bij de gebruiker; maak ze alleen op verzoek.

## Bestanden (`Features\<Feature>\`)

Eén klasse per bestand, namespace `AsyncHypotheek.<Project>.Features.<Feature>`
(bij het hoofdproject `AsyncHypotheek.Features.<Feature>`).

- `<Entity>Projector.cs`: `[AggregateProjector<TId, TEntity>] public partial class`
  met constanten `EventsTopic` (`<entity>-events`), `StateTopic`, `ErrorTopic`
  (`<entity>-errors`) en statische `Apply(...)`-methoden. `Apply` controleert dat
  de event-key overeenkomt met de payload en geeft `ApplyResults<T>.Fail(...)` bij
  ongeldige toestand (bestaat al, bestaat niet). Events zijn `record`s in
  hetzelfde bestand.
- `Create<Entity>.cs`: `Route`-constante, `HandleAsync` met `IKafkaProducer`;
  produceert het event en geeft `Results.Accepted(...)` terug. Dit is een
  geaccepteerd verzoek; verwerking is asynchroon.
- `Get<Entity>.cs`: `IUnitOfWork.GetRepository<TEntity, TId>().TryFindAsync`;
  `NotFound` of `Ok`.
- `Consumer.cs`: `Topic = <Entity>Projector.StateTopic`; publiceert naar
  `EventChannel<TEntity>`.
- `Realtime.cs`: `Results.ServerSentEvents(stream.Subscribe(...), eventType: "<entity>")`.
- `Feature.cs`: `extension(WebApplication app) { public WebApplication Map<Feature>() }`
  met `app.MapTopic(Consumer.Topic, Consumer.Handle)`,
  `app.MapProjector<...>(x => { EventsTopic/StateTopic/ErrorTopic })` en
  `app.MapGroup("/api/<feature>").WithTags(...)` met `MapGet`/`MapPost`.
  Geef routes uit de constanten van de handlers; sla onderdelen over die de
  gebruiker niet wil.

## Registratie en randvoorwaarden

1. Roep `app.Map<Feature>()` aan in `Configuration\MiddlewareConfig.cs` van het project.
2. Domeinentiteit in `Domain\`; ID's en value objects uit
   `AsyncHypotheek.Shared.Domain.ValueObjects` hergebruiken.
3. Voor PostgreSQL-opslag: `DbSet` en `IRepository<TEntity, TId>` in
   `Infrastructure\Storage\AppDbContext.cs`, een `IEntityTypeConfiguration<T>` in
   `Infrastructure\Storage\Configuration\` met `KafkaOffset` als concurrency token,
   en `services.AddMinimalKafkaAggregateStore()` (`Infrastructure\Kafka`) plus
   `services.AddEventChannels()` en Kafka-configuratie (`AddMinimalKafka`, `KafkaOptions`)
   in het project als die er nog niet zijn. Het FinancielePositie-skelet heeft
   deze Kafka-onderdelen nog niet.
4. Topics (`<entity>-events`, `<entity>-errors`, `<entity>` of meervoud) toevoegen
   aan de lijst in `src\AsyncHypotheek.AppHost\AppHost.cs` **en**
   `tools\create-topics.sh`. Het project moet in AppHost `.WithReference(kafka)`,
   `.WaitFor(kafka)` en `.WaitForCompletion(kafkaInit)` hebben.
5. Documentatie: werk `FlowChart.md` in de projectroot van de service bij volgens `AGENTS.md`: subgraph met
   endpoints (methode, volledige route, SSE), topics als `h-cyl`, projector,
   consumer, channel, store, database; noteer ontbrekende consumers, bijvoorbeeld
   voor de errors-topic.

## Verifiëren

1. Bouw het project. Vergrendelen draaiende processen DLL's, gebruik dan
   `dotnet msbuild <csproj> -t:Compile -p:UseAppHost=false`.
2. Start de DLL op een vrije poort (met benodigde connectionstring en Kafka) en
   controleer `/openapi/v1.json` in Development op de nieuwe routes.
3. Zonder Kafka of database: meld expliciet wat niet end-to-end getest is
   (produceren, projecteren, SSE).
4. Controleer dat het diagram klopt met de registraties in `Feature.cs` en
   `MiddlewareConfig.cs`.

## Valkuilen

- Alleen registreren wat bestaat; beschrijf ontbrekende consumers of
  onafgemaakte paden in de notities van de FlowChart.
- Pas niet-gerelateerde bestanden en bestaande features niet aan.
- Topic-namen komen uit de projector-constanten; hardcode ze niet elders.
