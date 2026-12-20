# AsyncHypotheek.FinancielePositie

Featureloos basisskelet voor toekomstige functionaliteit rond de financiele
positie. Het project mapt uitsluitend de standaard health-endpoints en, in
Development of Testing, OpenAPI en Scalar.

Het Leningdelen-domein, de bijbehorende HTTP-routes, Kafka-projector, persistente
projectie en tests zijn verplaatst naar `AsyncHypotheek.FinancieringsOpzet`.
FinancielePositie registreert geen eigen database of Kafka-verbinding meer.

Bij het opstarten past de service EF Core-migraties toe; een fout stopt het
opstarten. Voor terugdraaien van de eerste migratie wordt de tabel `Leningdelen`
verwijderd en gaan de daarin opgeslagen projecties verloren. Maak eerst een
back-up en bepaal een herstelplan.

## Leningdelen

`POST /api/leningdelen/` accepteert `financieringId`, `startdatum`,
`looptijdMaanden` en `rentevasteperiodeMaanden`. Beide perioden moeten positief
zijn en de rentevasteperiode mag niet langer zijn dan de looptijd. De service
roept geen andere service aan (zie ADR 0001); het bestaan van de financiering
wordt niet gecontroleerd.

Na validatie wordt een event naar Kafka verstuurd en volgt HTTP 202; ophalen via
`GET /api/leningdelen/{id}` kan tijdelijk 404 geven totdat projectie klaar is.
Updates zijn beschikbaar via `GET /api/leningdelen/{id}/realtime` (SSE).
De `Leningdelen`-collectie in het bestaande Financiering-aggregate wordt niet
bijgewerkt. De foutentopic heeft nog geen consumer. SSE-berichten zijn niet
persistent en bij een volle wachtrij van 100 berichten vervalt het oudste bericht.
De opslag van de projectie en publicatie naar de state-topic vormen geen bewezen
gezamenlijke transactie; bij een storing kan een realtime-update ontbreken. GET
leest de opgeslagen projectie. Herhaalde POST-verzoeken maken aparte leningdelen;
het endpoint biedt geen idempotency key.

De routes hebben momenteel geen authenticatie of autorisatie. Gebruik deze niet
voor vertrouwelijke klantgegevens buiten een passende beveiligde omgeving.

Gerichte tests: `dotnet run --project test\AsyncHypotheek.FinancielePositie.Tests\AsyncHypotheek.FinancielePositie.Tests.csproj`.
Deze tests gebruiken geen echte PostgreSQL- of Kafka-server.
