---
name: local-dev-aspire
description: Draait en debugt AsyncHypotheek lokaal met Aspire (Postgres, Redpanda, services), inclusief de Compose-tooling en .http-bestanden. Gebruik dit om de applicatie te starten, te testen of omgevingsproblemen te onderzoeken.
---

# Lokaal draaien

Zie ook `src/AsyncHypotheek.AppHost/README.md` en de skill `aspire-topology`.

## Starten

- `aspire run` (gebruikt `aspire.config.json`) of
  `dotnet run --project src/AsyncHypotheek.AppHost`.
- Dashboard: `https://localhost:18888`.
- Vereist een container runtime (Postgres, Redpanda). Controleer `docker info`.
- Bun is nodig voor de frontends, anders `-p:BuildFrontend=false`.

## Hulpmiddelen

- `tools/docker-compose.yaml` met `create-databases.sh`, `create-topics.sh`
  en `pgadmin.json` voor een handmatige omgeving zonder Aspire.
- `src/AsyncHypotheek/AsyncHypotheek.http` voor handmatige requests.

## Tips

- Verwerking is asynchroon: een `202 Accepted` betekent dat het event is
  geproduceerd; controleer de topics en projector-logs voor het resultaat.
- Migraties worden bij het starten toegepast door `AppDbContextMigrationService`.
