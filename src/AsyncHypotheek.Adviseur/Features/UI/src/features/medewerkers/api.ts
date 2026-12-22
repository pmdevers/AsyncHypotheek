import type { ApiClient } from "@/lib/api"

/** Matches the Adviseur API's MedewerkerItem contract (max 20 per call). */
export interface MedewerkerItem {
  id: string
  naam: string
}

export const medewerkersPath = "/api/medewerkers"

export function zoekMedewerkers(api: ApiClient, zoek: string, signal?: AbortSignal) {
  return api.get<MedewerkerItem[]>(`${medewerkersPath}?zoek=${encodeURIComponent(zoek.trim())}`, { signal })
}
