import type { DossierRij } from "./types"

export const datum = new Intl.DateTimeFormat("nl-NL", { dateStyle: "medium", timeZone: "Europe/Amsterdam" })

/** Names can be empty until the Hypotheekgever arrives: fall back to the Dossiernummer. */
export function hypotheekgever(rij: Pick<DossierRij, "hypotheekgeverNaam" | "dossiernummer">): string {
  return rij.hypotheekgeverNaam.trim() || rij.dossiernummer
}
