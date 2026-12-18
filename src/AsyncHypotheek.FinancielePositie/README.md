# AsyncHypotheek.FinancielePositie

Basisskelet voor het domein inkomen en financiele verplichtingen, gebaseerd op
AsyncHypotheek.Security. Het project kan zelfstandig of via Aspire worden gestart.

FinancielePositie gebruikt een eigen PostgreSQL-database,
`AsyncHypotheekFinancielePositie`. Aspire maakt deze database aan en configureert
`ConnectionStrings:financielepositiedb`. Bij zelfstandig starten moet deze
connectionstring zelf worden ingesteld, bijvoorbeeld via de omgevingsvariabele
`ConnectionStrings__financielepositiedb`. De Docker Compose-initializer
`tools\create-databases.sh` kan de database ook aanmaken voor lokale ontwikkeling.

Bij het opstarten past de service EF Core-migraties toe; een fout stopt het
opstarten. Voor terugdraaien van de eerste migratie wordt de tabel `Leningdelen`
verwijderd en gaan de daarin opgeslagen projecties verloren. Maak eerst een
back-up en bepaal een herstelplan.

## Leningdelen

`POST /api/leningdelen/` accepteert `financieringId`, `startdatum`,
`looptijdMaanden` en `rentevasteperiodeMaanden`. Beide perioden moeten positief
zijn en de rentevasteperiode mag niet langer zijn dan de looptijd. De service
controleert de financiering via `FinancieringService:BaseAddress` (standaard de
Aspire-servicenaam `http://async-hypotheek`; stel buiten Aspire een bereikbaar
adres in). Een nog niet geprojecteerde financiering kan tijdelijk 404 opleveren.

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
