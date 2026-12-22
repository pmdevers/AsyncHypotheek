import type { DossierPagina, DossierRij } from "@/features/dossiers/types"

export interface Sessie {
  subjectId: string
  domain: string
  email: string
  name: string
  expiresAt: string
}

/** Matches Security's SessionResponse contract. */
export function aSessie(overrides: Partial<Sessie> = {}): Sessie {
  return {
    subjectId: "11111111-1111-1111-1111-111111111111",
    domain: "Adviseur",
    email: "adviseur@example.nl",
    name: "Anna de Vries",
    expiresAt: "2030-01-01T12:00:00Z",
    ...overrides,
  }
}

/** Matches the Adviseur API's DossierRow contract. */
export function aDossier(overrides: Partial<DossierRij> = {}): DossierRij {
  return {
    dossierId: "22222222-2222-2222-2222-222222222222",
    dossiernummer: "D-2026-0001",
    aangemaaktOp: "2026-03-05T10:00:00+01:00",
    status: "Open",
    hypotheekgeverNaam: "Jan Jansen",
    regiseurNaam: "Anna de Vries",
    aantalFinancieringen: 1,
    ...overrides,
  }
}

/** Matches ListDossiers.Response. */
export function aDossierPagina(items: DossierRij[] = [aDossier()], overrides: Partial<DossierPagina> = {}): DossierPagina {
  return { items, pagina: 1, grootte: 25, totaal: items.length, ...overrides }
}
