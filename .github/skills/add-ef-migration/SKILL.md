---
name: add-ef-migration
description: Maakt een EF Core-migratie aan voor een AsyncHypotheek-project (AsyncHypotheek, FinancielePositie of Security). Gebruik dit alleen op verzoek van de gebruiker, wanneer het EF-model of een entiteitsconfiguratie is gewijzigd.
---

# EF Core-migratie toevoegen

Migraties horen bij de gebruiker: maak ze alleen op verzoek.

Projecten met migraties (`Infrastructure/Storage/Migrations`):

- `src/AsyncHypotheek`
- `src/AsyncHypotheek.FinancielePositie`
- `src/AsyncHypotheek.Security`

## Vooraf bevestigen

1. Welk project en welke naam (PascalCase, werkwoord, bijv. `AddDocument`)?
2. Is de modelwijziging (entiteit en `Infrastructure/Storage/Configurations`)
   al klaar en gebouwd?

## Stappen

1. `dotnet build AsyncHypotheek.slnx`.
2. Maak de migratie in het gekozen project:
   `dotnet ef migrations add <Naam> --project src/<Project> --startup-project src/<Project> --output-dir Infrastructure/Storage/Migrations`
   (installeer `dotnet-ef` eerst als het ontbreekt).
3. Controleer `<timestamp>_<Naam>.cs` en de gewijzigde `AppDbContextModelSnapshot.cs`:
   alleen de bedoelde wijzigingen, geen onbedoelde drops.
4. Migraties worden bij het starten toegepast door
   `AppDbContextMigrationService`; pas dat niet aan.
5. Bouw en draai de tests van het project.

## Niet doen

- Bestaande, al toegepaste migraties bewerken of verwijderen.
- Handmatig een snapshot of Designer-bestand aanpassen.
