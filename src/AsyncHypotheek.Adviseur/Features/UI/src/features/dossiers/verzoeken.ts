import type { ApiClient } from "@/lib/api"
import { dossiersPath } from "./api"

export interface Ontvangst {
  dossierId: string
  verzoekId?: string
}

export interface DossierUitkomst {
  verzoekId: string
  dossierId: string
  actie: number
  geslaagd: boolean
  code: string
  financieringId: string | null
  ingediendOp: string | null
}

export function maakVerzoeksleutel() {
  const onbevestigd = new Map<string, string>()
  return {
    voor(invoer: string): RequestInit {
      const id = onbevestigd.get(invoer) ?? crypto.randomUUID()
      onbevestigd.set(invoer, id)
      return { headers: { "Idempotency-Key": id } }
    },
    bevestig(invoer: string) {
      onbevestigd.delete(invoer)
    },
  }
}

export function haalUitkomst(api: ApiClient, id: string, signal: AbortSignal) {
  return api.get<DossierUitkomst>(`${dossiersPath}/verzoeken/${encodeURIComponent(id)}`, { signal })
}
