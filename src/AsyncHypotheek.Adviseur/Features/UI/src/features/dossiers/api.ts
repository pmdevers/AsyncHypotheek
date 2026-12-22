import type { ApiClient } from "@/lib/api"
import type { Ontvangst } from "./verzoeken"
import { standaardGrootte, type DossierDetail, type Medewerker, type DossierPagina, type DossierZoekopdracht } from "./types"

export const dossiersPath = "/api/dossiers"

export function dossiersUrl(zoekopdracht: DossierZoekopdracht, grootte = standaardGrootte): string {
  const params = new URLSearchParams()
  if (zoekopdracht.zoek) params.set("zoek", zoekopdracht.zoek)
  params.set("sorteer", zoekopdracht.sorteer)
  if (zoekopdracht.status) params.set("status", zoekopdracht.status)
  params.set("pagina", String(zoekopdracht.pagina))
  params.set("grootte", String(grootte))
  return `${dossiersPath}?${params}`
}

export function haalDossiers(api: ApiClient, zoekopdracht: DossierZoekopdracht, signal?: AbortSignal) {
  return api.get<DossierPagina>(dossiersUrl(zoekopdracht), { signal })
}

export function haalDossier(api: ApiClient, dossierId: string, signal?: AbortSignal) {
  return api.get<DossierDetail>(`${dossiersPath}/${encodeURIComponent(dossierId)}`, { signal })
}

export const dossierStreamPath = `${dossiersPath}/stream`

export const medewerkersPath = "/api/medewerkers"

export function zoekMedewerkers(api: ApiClient, zoek: string, signal?: AbortSignal) {
  const term = zoek.trim()
  const query = term ? `?${new URLSearchParams({ zoek: term })}` : ""
  return api.get<Medewerker[]>(`${medewerkersPath}${query}`, { signal })
}

/** Hands the Dossier over to another Medewerker; 202 means accepted, the read model follows asynchronously. */
export function draagDossierOver(api: ApiClient, dossierId: string, regiseurId: string, request?: RequestInit) {
  return api.post<Ontvangst & { regiseurId: string }>(
    `${dossiersPath}/${encodeURIComponent(dossierId)}/regiseur`,
    { regiseurId },
    request,
  )
}
