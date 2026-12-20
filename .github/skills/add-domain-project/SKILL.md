---
name: add-domain-project
description: Voegt een nieuw domein/service-project toe aan AsyncHypotheek (bijv. AsyncHypotheek.FinancielePositie), gebaseerd op AsyncHypotheek.Security. Gebruik dit wanneer een nieuw project, domein of microservice met eigen database moet worden aangemaakt en geregistreerd in solution, Aspire, Compose en documentatie.
---

# Nieuw domeinproject toevoegen

Gebruik `AsyncHypotheek.Security` als sjabloon en `AsyncHypotheek.FinancielePositie`
als referentie voor een minimaal skelet. Vervang `<Naam>` door de projectnaam
(PascalCase, bijv. `FinancielePositie`), `<naam>` door de lowercase variant
(bijv. `financielepositie`) en `<kebab>` door de kebab-case variant
(bijv. `financiele-positie`).

## Vooraf bevestigen

Vraag de gebruiker (een vraag tegelijk) als het niet duidelijk is:

1. Alleen een skelet, of ook Kafka, domeinmodel en projectors uit Security?
2. Eigen PostgreSQL-database, of geen database?
3. Hoort het project in Aspire te draaien?

Standaard: skelet, eigen database, geen Kafka, wel in Aspire. Neem geen
Security-specifieke inhoud over (User, UserProjector, migraties, DbSets,
Kafka-aggregate store).

## Stappen

1. **Project** `src\AsyncHypotheek.<Naam>\AsyncHypotheek.<Naam>.csproj`
   (`Microsoft.NET.Sdk.Web`, net10.0). Kopieer de opzet van Security:
   Generators (analyzer), ServiceDefaults en Shared als projectreferenties; geen
   `UserSecretsId`. Packages (versies staan centraal in `Directory.Packages.props`):
   `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`, `Serilog.*`; met database
   ook `Npgsql.EntityFrameworkCore.PostgreSQL` en `Microsoft.EntityFrameworkCore.Design`
   (PrivateAssets=all). Voeg `Folder Include` toe voor lege mappen.
2. **Mappenstructuur** zoals Security: `Configuration`, `Domain`, `Features`,
   `Infrastructure\Kafka`, `Infrastructure\Storage\Configuration`,
   `Infrastructure\Storage\Migrations`, `Properties`.
3. **Code**
   - `Program.cs`: `AddServiceDefaults`, `AddLoggerConfigs`, `AddInfrastructure`
	 (alleen met database), `AddServiceConfigs`, `UseAppMiddleware`,
	 `MapDefaultEndpoints`.
   - `Configuration\LoggerConfig.cs`, `ServicesConfig.cs` (OpenAPI),
	 `MiddlewareConfig.cs` (`/ready`, `/startup`, `/liveness`; OpenAPI en Scalar
	 alleen in Development/Testing).
   - Met database: `Infrastructure\Extensions.cs` (leest
	 `ConnectionStrings:<naam>db`, faalt expliciet als die ontbreekt),
	 `Infrastructure\Storage\AppDbContext.cs` (zonder DbSets, `IUnitOfWork`,
	 `ApplyConfigurationsFromAssembly`) en `AppDbContextExtensions.cs`
	 (Npgsql, timeout 15 s, retry, scoped `IUnitOfWork`). Voeg geen
	 migratieservice toe tenzij de gebruiker migraties wil.
   - Gebruik namespaces `AsyncHypotheek.<Naam>.*`.
4. **Bestanden**: `appsettings.json`, `appsettings.Development.json`,
   `Properties\launchSettings.json` (kies vrije poorten; controleer met
   `rg "localhost:\d+" src --glob launchSettings.json`) en een korte `README.md`.
5. **Registratie**
   - `AsyncHypotheek.slnx`: `dotnet sln AsyncHypotheek.slnx add <csproj> --solution-folder src`.
   - `src\AsyncHypotheek.AppHost\AsyncHypotheek.AppHost.csproj`: `ProjectReference`.
   - `src\AsyncHypotheek.AppHost\AppHost.cs`: `postgres.AddDatabase("<naam>db", "AsyncHypotheek<Naam>")`
	 en `builder.AddProject<Projects.AsyncHypotheek_<Naam>>("<kebab>")` met
	 `.WithReference(db).WaitFor(db)`; voeg bij Kafka ook `kafka` en `kafkaInit` toe.
   - `tools\create-databases.sh`: databasenaam toevoegen aan `databases`.
6. **Documentatie**: werk `FlowChart.md` in de projectroot van de service bij volgens `AGENTS.md` (routes,
   consumers, databases; wat nog niet geregistreerd is in de notities).

## Verifiëren

1. `dotnet build src\AsyncHypotheek.<Naam>\AsyncHypotheek.<Naam>.csproj` zonder
   fouten of nieuwe waarschuwingen. Draait er een debugsessie die DLL's
   vergrendelt, compileer dan met `dotnet msbuild <csproj> -t:Compile -p:UseAppHost=false`.
2. AppHost compileren: `dotnet msbuild src\AsyncHypotheek.AppHost\AsyncHypotheek.AppHost.csproj -t:Compile -p:BuildProjectReferences=false`.
3. Start de DLL met `--urls http://127.0.0.1:<poort>` (met database eerst
   `ConnectionStrings__<naam>db` zetten) en controleer `/ready`, `/health` en
   in Development `/openapi/v1.json`; in Production moeten die laatste 404 geven.
   Zonder connectionstring moet de app met een duidelijke fout stoppen.
4. Stop gestarte processen met hun specifieke proces-ID en ruim tijdelijke bestanden op.

## Valkuilen

- Meld expliciet dat een echte databaseverbinding niet is getest als er geen
  PostgreSQL beschikbaar is.
- Pas bestaande projecten niet aan buiten de registratiepunten hierboven.
- Controleer `git status` zodat bestaande, niet-gerelateerde wijzigingen
  onaangeroerd blijven.
