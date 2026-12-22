export type Dossierstatus = "Open" | "OfferteAangevraagd"
export type Sortering = "achternaam" | "aangemaakt"

export const dossierstatussen: readonly Dossierstatus[] = ["Open", "OfferteAangevraagd"]
export const sorteringen: readonly Sortering[] = ["achternaam", "aangemaakt"]

/** Matches the Adviseur API's DossierRow contract. */
export interface DossierRij {
  dossierId: string
  dossiernummer: string
  aangemaaktOp: string
  status: Dossierstatus
  hypotheekgeverNaam: string
  regiseurNaam: string
  aantalFinancieringen: number
  /** Bumped on every read-model write; lower versions of the same Dossier are stale. */
  versie: number
}

/** Matches ListDossiers.Response. */
export interface DossierPagina {
  items: DossierRij[]
  pagina: number
  grootte: number
  totaal: number
}

export interface DossierZoekopdracht {
  zoek: string
  sorteer: Sortering
  status: Dossierstatus | null
  pagina: number
}

export const standaardGrootte = 25

/** Matches GetDossier.Response. Linked IDs are present only on greenfield HTTP detail. */
export interface DossierDetail extends DossierRij {
  hypotheekgeverId: string | null
  financieringIds?: string[]
}

export type DossierWijzigingType = "bijgewerkt" | "verwijderd"

/** The `data:` of an SSE `dossier` event (DossierEvent in the Adviseur API). */
export interface DossierEvent {
  type: DossierWijzigingType
  dossierId: string
  versie: number
  dossier: DossierDetail | null
}

/** Matches MedewerkerItem (names only). */
export interface Medewerker {
  id: string
  naam: string
}
