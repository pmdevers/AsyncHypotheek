# AsyncHypotheek.FinancielePositie

Financiële Positie bevestigt financieringen voor Aanvragen via Kafka. Hiervoor
zijn geen HTTP-routes. Zie [FlowChart.md](FlowChart.md) voor de datastroom.

## Configuratie en beheer

- `Aanvragen:Enabled=true` activeert de consumer en de relay; vereist
  `ConnectionStrings:kafka` en `ConnectionStrings:financielepositiedb`.
- `Aanvragen:InitializeDatabase=true` initialiseert het nieuwe, lege EF-schema
  bij opstarten. Aspire zet dit voor de greenfield-omgeving. Gebruik bij een
  aparte uitrol één initialiserende instantie. Dit is geen migratie en past een
  bestaand schema niet aan.
- Met `Aanvragen:Enabled=true` controleren `/ready`, `/startup` en `/health`
  of de service `dossierbindingen` kan lezen. Een lege tabel is klaar; een
  onbereikbare database of ontbrekende tabel geeft HTTP 503. Deze probes
  controleren Kafka niet. `/liveness` hangt niet af van externe systemen.
- De eerste geldige `FinancieringVoorDossier` legt de `Dossierbinding` en
  versie 1 vast. De `FinancieringId` en de geaccepteerde `VerzoekId` worden
  elk maar één keer gebruikt. Het verzoekcontract bevat geen versie of
  bewerking voor wijzigingen of intrekking.
- Controleer bij publicatiestoringen de relaywaarschuwingen en het aantal
  rijen in `dossierbindingen` waarvoor `gepubliceerd` `false` is. De relay
  hervat bij herstart. Een onzekere uitkomst kan dezelfde bevestiging opnieuw
  opleveren; downstream kan dedupliceren op `FinancieringId` en `Bronversie`.
  Bewaar de tabel en consumer-offsets bij uit- en weer inschakelen; alleen een
  inputreplay in dezelfde database leidt niet tot herpublicatie van reeds
  bevestigde rijen.

## Tests

```powershell
dotnet test --project test/AsyncHypotheek.FinancielePositie.Tests/AsyncHypotheek.FinancielePositie.Tests.csproj -c Release
```

De expliciete Kafka-contracttest vereist `FP_TEST_KAFKA` (een lege,
afzonderlijke Kafka-broker) en `FP_TEST_POSTGRES` (een PostgreSQL-verbinding met
rechten om een tijdelijke testdatabase aan te maken en te verwijderen).
De expliciete schema-probetest in `HealthEndpointTests` vereist alleen
`FP_TEST_POSTGRES`.
Selecteer de Kafka-contracttest met:

```powershell
dotnet test --project test/AsyncHypotheek.FinancielePositie.Tests/AsyncHypotheek.FinancielePositie.Tests.csproj -c Release -- --treenode-filter '/*/*/KafkaContractTests/EenmaligeBindingBlijftNaPublicatiefoutEnHerstartBeschikbaar'
```
