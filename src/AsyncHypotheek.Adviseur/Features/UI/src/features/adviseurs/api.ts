import type { ApiClient } from "@/lib/api"

/** Matches the Adviseur API's AdviseurItem contract (max 20 per call). */
export interface AdviseurItem {
  id: string
  naam: string
}

export const adviseursPath = "/api/adviseurs"

export function zoekAdviseurs(api: ApiClient, zoek: string, signal?: AbortSignal) {
  return api.get<AdviseurItem[]>(`${adviseursPath}?zoek=${encodeURIComponent(zoek.trim())}`, { signal })
}
