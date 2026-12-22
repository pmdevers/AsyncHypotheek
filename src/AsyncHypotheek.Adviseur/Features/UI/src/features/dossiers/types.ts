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
