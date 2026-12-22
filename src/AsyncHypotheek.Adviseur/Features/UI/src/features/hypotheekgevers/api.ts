import type { ApiClient } from "@/lib/api"

/** Matches the Adviseur API's HypotheekgeverItem contract (max 20 per call). */
export interface HypotheekgeverItem {
  id: string
  naam: string
}

export const hypotheekgeversPath = "/api/hypotheekgevers"

export function zoekHypotheekgevers(api: ApiClient, zoek: string, signal?: AbortSignal) {
  return api.get<HypotheekgeverItem[]>(`${hypotheekgeversPath}?zoek=${encodeURIComponent(zoek.trim())}`, { signal })
}

/** 202: the Hypotheekgever shows up in the list asynchronously. */
export function maakHypotheekgever(api: ApiClient, invoer: { voornaam: string; achternaam: string }) {
  return api.post<{ hypotheekgeverId: string }>(hypotheekgeversPath, invoer)
}
