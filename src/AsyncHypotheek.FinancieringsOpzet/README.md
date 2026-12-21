# AsyncHypotheek.FinancieringsOpzet

Domeinservice voor financieringsopzet. De `Leningdelen`-feature is afkomstig uit
`AsyncHypotheek.FinancielePositie` en gebruikt de eigen PostgreSQL-database
`AsyncHypotheekFinancieringsOpzet` via
`ConnectionStrings:financieringsopzetdb`.

Aspire levert de database-, Kafka- en `async-hypotheek`-referenties aan. Bij
zelfstandig starten moeten `ConnectionStrings__financieringsopzetdb` en
`ConnectionStrings__kafka` bereikbaar zijn; `FinancieringService:BaseAddress`
moet standaard naar de Financiering-service wijzen. Zonder de database-
connectionstring stopt de service expliciet tijdens het opstarten.

Bij opstarten worden de EF Core-migraties toegepast. De eerdere `Leningdelen`-
data uit `AsyncHypotheekFinancielePositie` wordt niet automatisch naar deze
database gemigreerd. Plan bij een bestaande omgeving een expliciete data-
migratie, validatie en rollback voordat de oude database wordt uitgefaseerd.

`POST /api/leningdelen/` valideert een bestaande financiering via HTTP en geeft
na productie van een event HTTP 202. `GET /api/leningdelen/{id}` leest de
projectie; de realtime-route is een SSE-endpoint. OpenAPI en Scalar zijn alleen
beschikbaar in Development en Testing.

Gerichte tests: `dotnet run --project test\AsyncHypotheek.FinancieringsOpzet.Tests\AsyncHypotheek.FinancieringsOpzet.Tests.csproj`.
Deze tests gebruiken geen echte PostgreSQL- of Kafka-server.
