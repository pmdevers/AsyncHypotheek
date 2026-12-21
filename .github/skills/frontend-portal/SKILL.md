---
name: frontend-portal
description: Werkt aan de Vue-frontends in Features/UI van de Klant-, Adviseur- en Acceptant-services (Bun, Vite, Vitest, Tailwind, shadcn-vue). Gebruik dit bij het wijzigen of toevoegen van UI-code, componenten of frontend-tests.
---

# Frontend-portal

Volg [ADR 0008](../../../docs/architecture/decisions/0008-frontend-technology-and-embedding.md).

Locaties: `src/AsyncHypotheek.{Klant,Adviseur,Acceptant}/Features/UI/`.

## Regels

- Alleen Bun, Vite, Vitest, Tailwind CSS en shadcn-vue (Vue 3). Voeg niets
  buiten deze lijst toe zonder nieuwe ADR (zie skill `add-adr`).
- Een frontend praat alleen via HTTP/SSE met de eigen service (ADR 0001).
- `dist` wordt niet gecommit; het wordt ingebed via `src/Frontend.targets`.
- API-routes moeten vóór `MapUI()` gemapt zijn (index.html-fallback).

## Commando's (in `Features/UI`)

- `bun install`
- `bun run dev`
- `bun run test` (Vitest)
- `bun run build` (`vue-tsc --noEmit` + `vite build`)
- Component toevoegen: `bunx --bun shadcn-vue@latest add <component>`

Bij .NET-builds zonder Bun: `-p:BuildFrontend=false`.

## Afronden

Draai `bun run test` en `bun run build` in de gewijzigde frontend. Wijzigde je
routes of SSE-endpoints, werk dan `FlowChart.md` bij (skill `maintain-flowchart`).
