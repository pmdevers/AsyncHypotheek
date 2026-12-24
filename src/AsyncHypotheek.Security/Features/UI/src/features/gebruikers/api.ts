import type { ApiClient } from "@/lib/api"
import type { GebruikersPagina, NieuweGebruiker, Rol, Uitnodiging } from "./types"

const basis = "/auth/gebruikers"
export const paginaGrootte = 25

export function lijstGebruikers(api: ApiClient, zoek: string, skip: number, take = paginaGrootte) {
  const query = new URLSearchParams({ skip: String(skip), take: String(take) })
  if (zoek) query.set("zoek", zoek)
  return api.get<GebruikersPagina>(`${basis}?${query}`)
}

export function maakGebruiker(api: ApiClient, gebruiker: NieuweGebruiker) {
  return api.post<Uitnodiging & { subjectId: string }>(basis, {
    email: gebruiker.email,
    voornaam: gebruiker.voornaam,
    achternaam: gebruiker.achternaam,
    roles: gebruiker.roles,
  })
}

export function nieuweUitnodiging(api: ApiClient, subjectId: string) {
  return api.post<Uitnodiging>(`${basis}/${subjectId}/uitnodiging`)
}

export function wijsRolToe(api: ApiClient, subjectId: string, rol: Rol) {
  return api.put<void>(`${basis}/${subjectId}/rollen/${rol}`)
}

export function verwijderRol(api: ApiClient, subjectId: string, rol: Rol) {
  return api.delete<void>(`${basis}/${subjectId}/rollen/${rol}`)
}

export function deactiveer(api: ApiClient, subjectId: string) {
  return api.post<void>(`${basis}/${subjectId}/deactiveren`)
}

export function activeer(api: ApiClient, subjectId: string) {
  return api.post<void>(`${basis}/${subjectId}/activeren`)
}
