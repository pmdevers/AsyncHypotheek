export const rollen = ["Klant", "Adviseur", "Acceptant", "Beheerder"] as const
export type Rol = (typeof rollen)[number]

export type GebruikerStatus = "Uitgenodigd" | "Actief" | "Gedeactiveerd"

export interface Gebruiker {
  subjectId: string
  email: string
  name: string
  roles: string[]
  status: GebruikerStatus
  isSystem: boolean
}

export interface GebruikersPagina {
  items: Gebruiker[]
  total: number
}

export interface NieuweGebruiker {
  email: string
  voornaam: string
  achternaam: string
  roles: Rol[]
}

/** Response of create and reissue; the link is shown once and never stored. */
export interface Uitnodiging {
  subjectId: string
  email: string
  inviteLink: string
  expiresAt: string
}
