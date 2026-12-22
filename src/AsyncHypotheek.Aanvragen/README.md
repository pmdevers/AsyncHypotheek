# AsyncHypotheek.Aanvragen

Greenfield schrijver voor Dossiers. Aanvragen leest lokale bronstanden via Kafka
en neemt de beslissingen over aanmaken, Regisseur wijzigen, Financiering koppelen
en offerte aanvragen. `FinancieringVoorbereiden` verifieert de actuele Regisseur
en de Open status en verstuurt een opdracht naar Financiële Positie. Het is geen
koppeling of bevestiging. Zie [FlowChart.md](FlowChart.md).

## Lokaal starten

| Configuratievariabele | Waarde |
| --- | --- |
| `ConnectionStrings__aanvragendb` | Verbindingsstring voor een eigen, lege PostgreSQL-database |
| `ConnectionStrings__kafka` | Kafka-bootstrapadres; alternatief: `Kafka:Common:bootstrap.servers` |
| `Aanvragen__PortalKey` | Gedeelde ondertekeningssleutel met Adviseur: 32 willekeurige bytes in Base64 |
| `Aanvragen__FinanceKey` | Gedeelde ondertekeningssleutel met Financiële Positie: 32 willekeurige bytes in Base64 |
| `Aanvragen__InitializeDatabase` | Alleen expliciet `true` om een leeg schema aan te maken (`EnsureCreated`) |

Aspire kan beide verbindingsstrings injecteren. Beide sleutels zijn verplicht
bij het starten; geef ze mee via secretconfiguratie, niet via broncode. Zonder de
expliciete vlag voert Aanvragen geen schema-initialisatie uit. `EnsureCreated`
werkt niet als migratie of schema-upgrade en vereist een eigen lege database. Nummers
komen uit een database-sequentie (`A-00000001`, enz.); gaten zijn toegestaan.
De launch profile gebruikt `http://localhost:5191`; buiten het profiel kan
`ASPNETCORE_URLS=http://127.0.0.1:0` een vrije poort kiezen.

`/ready`, `/startup` en `/health` controleren het Aanvragenschema, niet de
bereikbaarheid van Kafka of de versheid van brongegevens. `/liveness` (en
`/alive` in Development) controleert alleen het proces.

## Kafka en herstel

- Maak vooraf alle topics uit het diagram aan. Gebruik een afzonderlijke
  greenfield broker/topicset zonder de oude schrijver op `dossiers`. Het
  bijbehorende `async-hypotheek-aanvragen` consumer group hoort bij deze
  Aanvragendatabase.
- Vertrouw `ActorId` alleen vanuit de geauthenticeerde Adviseur-backend: geef
  alleen die backend schrijfrechten op `dossier-verzoeken`. Beperk ook
  bronwriters en lezers van `dossier-aanvragen`/`dossier-uitkomsten` met
  broker-ACL's. Het dossierbeeld bevat noodzakelijke persoonsgegevens: bescherm
  de database, backups en topicdata; log geen payloads.
- MinimalKafka commit offsets pas nadat de handler is geslaagd. PostgreSQL
  serialiseert concurrerende wijzigingen; bij een conflict wordt de transactie
  met een nieuwe snapshot herhaald. Na een blijvende databasefout stopt de
  consumer zonder de betrokken offset te committen; herstel de database en
  herstart. Ongeldige Kafka-enveloppen zonder bruikbare correlatie worden
  gelogd op topic/partitie/offset, zonder payload.
- Financiële bronversies lopen per Financiering alleen op. Een hogere versie
  verdringt de vorige ook als het beeld onvolledig is; een gewijzigde binding
  maakt de Financiering niet beschikbaar voor een ander Dossier. Voor
  betrokkenen dienen Kafka-offsets per sleutel als bronvolgorde: wijzig de
  partitionering van die state-topics niet zonder de projecties opnieuw op te
  bouwen. Financiële Positie publiceert bij voorbereiding de eerste versie;
  dit traject voegt geen bronactie toe om die Financiering later te wijzigen
  of in te trekken.
- De relay probeert openstaande berichten opnieuw met `acks=all`. Een fout
  houdt het oudste openstaande bericht vast; controleer aanhoudende
  outbox-waarschuwingen en Kafka-beschikbaarheid. Verwijder geen openstaande
  records. Na een verloren bevestiging kan hetzelfde beeld opnieuw op Kafka
  komen; ontdubbel op `DossierId`.
- De inbox bewaart de oorspronkelijke uitkomst en een vingerafdruk van het
  volledige geaccepteerde verzoek in dezelfde transactie als de zakelijke
  beslissing. Na Redis-verlies kan de Adviseur opnieuw hetzelfde verzoek met
  dezelfde `Idempotency-Key` sturen. Alleen dezelfde actor met exact dezelfde
  verzoekgegevens (inclusief financieringsopzet) krijgt de opgeslagen uitkomst
  opnieuw op `dossier-uitkomsten`, tenzij die al klaarstaat voor aflevering.
  Een afwijking onder hetzelfde `VerzoekId` publiceert niets. De beslissing
  wordt niet opnieuw genomen; het dossierbeeld, de dossierstand en de
  financieringsopdracht worden niet opnieuw aangemaakt.
- Voor volledig herstel van de Redis-projectie consumeer je `dossier-uitkomsten`
  en `dossiers` opnieuw vanaf de vroegste benodigde behouden offsets (stop de
  Adviseur-projectie bij het resetten van offsets). `dossiers` herstelt de
  keuzelijst van gekoppelde Financieringen. Stem retentie af op het
  herstelvenster. Een nieuwe zakelijke poging na een afwijzing vereist een
  nieuw `VerzoekId`.

### Outbox-achterstand controleren

Voer op `aanvragendb` met een alleen-lezen rol uit. De query toont alleen het
aantal berichten zonder aflevermarkering en de leeftijd van het oudste daarvan
(nul bij een lege wachtrij); een bericht dat de relay nu verstuurt telt nog mee.

```sql
BEGIN READ ONLY;
SELECT count(*) AS openstaand,
       COALESCE(CURRENT_TIMESTAMP - min("VastgelegdOp"), interval '0') AS oudste_leeftijd
FROM "Outbox"
WHERE "AfgeleverdOp" IS NULL;
COMMIT;
```

Onderzoek bij oplopende leeftijd de relay-waarschuwingen en Kafka-beschikbaarheid.
Wijzig geen aflevermarkeringen om een achterstand weg te werken.

## Tests

```powershell
dotnet build src/AsyncHypotheek.Aanvragen -c Release
dotnet test --project test/AsyncHypotheek.Aanvragen.Tests -c Release
```

Stel voor de PostgreSQL-integratietests `AANVRAGEN_TEST_POSTGRES` in op een
geïsoleerde testserver. De testgebruiker moet databases mogen aanmaken en
verwijderen; de tests gebruiken alleen zelf aangemaakte, willekeurig benoemde
databases en simuleren Kafka-bevestiging/verlies aan de publicatiegrens.
