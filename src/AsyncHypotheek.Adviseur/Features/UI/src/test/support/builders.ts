import type { DossierDetail, DossierEvent, DossierPagina, DossierRij } from "@/features/dossiers/types"

export interface Sessie {
  subjectId: string
  roles: string[]
  email: string
  name: string
  expiresAt: string
}

/** Matches Security's SessionResponse contract. */
export function aSessie(overrides: Partial<Sessie> = {}): Sessie {
  return {
    subjectId: "11111111-1111-1111-1111-111111111111",
    roles: ["Adviseur"],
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
    versie: 1,
    ...overrides,
  }
}

/** Matches ListDossiers.Response. */
export function aDossierPagina(items: DossierRij[] = [aDossier()], overrides: Partial<DossierPagina> = {}): DossierPagina {
  return { items, pagina: 1, grootte: 25, totaal: items.length, ...overrides }
}

/** Matches GetDossier.Response. */
export function aDossierDetail(overrides: Partial<DossierDetail> = {}): DossierDetail {
  return { ...aDossier(), hypotheekgeverId: "33333333-3333-3333-3333-333333333333", ...overrides }
}

/** Matches the SSE `dossier` event payload; "bijgewerkt" carries the full Dossier by default. */
export function aDossierEvent(overrides: Partial<DossierEvent> = {}): DossierEvent {
  const dossier = overrides.dossier === undefined && overrides.type !== "verwijderd" ? aDossierDetail() : overrides.dossier ?? null
  return {
    type: "bijgewerkt",
    dossierId: dossier?.dossierId ?? aDossier().dossierId,
    versie: dossier?.versie ?? 1,
    ...overrides,
    dossier,
  }
}
