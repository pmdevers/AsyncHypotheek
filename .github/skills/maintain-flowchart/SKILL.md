---
name: maintain-flowchart
description: Werkt de FlowChart.md van een AsyncHypotheek-service bij na wijzigingen in HTTP-routes, Kafka-topics, consumers, projectors of datastromen. Gebruik dit na elke wijziging in die onderdelen.
---

# FlowChart bijhouden

Elke service heeft `src/<Project>/FlowChart.md`. De volledige regels staan in
[docs/architecture/flowchart-maintenance.md](../../../docs/architecture/flowchart-maintenance.md);
lees die eerst.

## Stappen

1. Volg registraties vanuit `Program.cs` via `Configuration/MiddlewareConfig.cs`
   en de `Feature.cs`-bestanden. Los routeprefixen, constanten en HTTP-methoden
   op uit de code.
2. Werk het `flowchart LR`-diagram bij:
   - rechthoeken voor endpoints, handlers, consumers, projectors, channels, stores;
   - Kafka-topics: `id@{ shape: h-cyl, label: "topic-name" }`;
   - database: `id[("label")]`;
   - geen HTTP-pijlen tussen services (ADR 0001).
3. Toon alleen geregistreerd gedrag als actief; noteer ontbrekende consumers of
   onvolledige paden apart en verwijder verouderde notities.
4. Controleer het diagram tegen de code en render het Mermaid-blok als er een
   renderer beschikbaar is.
