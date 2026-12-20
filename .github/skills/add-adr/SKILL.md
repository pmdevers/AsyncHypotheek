---
name: add-adr
description: Voegt een architectuurbeslissing (ADR) toe of vervangt er een in docs/architecture/decisions. Gebruik dit wanneer een conventie, technologiekeuze of architectuurregel verandert.
---

# ADR toevoegen

ADR's staan in `docs/architecture/decisions/` als `NNNN-title.md` (kebab-case).

## Stappen

1. Bepaal het volgende nummer uit `README.md` van die map en lees de
   gerelateerde ADR's.
2. Maak het bestand met deze structuur:

   ```markdown
   # ADR NNNN: <Titel>

   - Status: Accepted
   - Date: <yyyy-MM-dd>

   ## Context
   ## Decision
   ## Consequences
   ```

3. Vervangt het een eerdere ADR? Zet daar de status op
   `Superseded by NNNN` en herschrijf de inhoud niet.
4. Voeg een regel toe aan de tabel in `docs/architecture/decisions/README.md`
   en aan de lijst "Repository conventions" in `AGENTS.md`.
5. Pas betrokken skills aan als die de oude conventie noemen.
