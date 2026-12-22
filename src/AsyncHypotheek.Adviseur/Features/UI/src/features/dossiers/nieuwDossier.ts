import { ApiError, type ApiClient } from "@/lib/api"
import { maakHypotheekgever } from "@/features/hypotheekgevers/api"
import { dossiersPath, haalDossier } from "./api"
import type { Ontvangst } from "./verzoeken"

export interface NieuwDossierInvoer {
  regiseurId: string
  /** An existing Hypotheekgever, or the name of a new one (created first). */
  hypotheekgever: { id: string } | { voornaam: string; achternaam: string }
}

export interface NieuwDossierOpties {
  wacht?: (ms: number) => Promise<void>
  /** Poll window for the Dossier to be projected. */
  zichtbaarTotMs?: number
  /** Poll window for a just-created Hypotheekgever to reach the Adviseur list. */
  hypotheekgeverTotMs?: number
  interval?: number
  request?: RequestInit
}

const standaardWacht = (ms: number) => new Promise<void>((resolve) => setTimeout(resolve, ms))

/** The Hypotheekgever is created but not yet visible: the Dossier create answers 400 until it is. */
export const hypotheekgeverOnbekend = "hypotheekgever_onbekend"

/** Creates a Hypotheekgever (when new) and returns its id. Kept apart so a retry never creates it twice. */
export async function zorgVoorHypotheekgever(api: ApiClient, invoer: NieuwDossierInvoer["hypotheekgever"]): Promise<string> {
  if ("id" in invoer) return invoer.id
  return (await maakHypotheekgever(api, invoer)).hypotheekgeverId
}

/**
 * Creates the Dossier, retrying while the Hypotheekgever is not visible yet, then polls until the Dossier is
 * projected. Resolves `zichtbaar: false` on timeout: the live stream will add the row.
 */
export async function maakDossier(
  api: ApiClient,
  regiseurId: string,
  hypotheekgeverId: string,
  { wacht = standaardWacht, zichtbaarTotMs = 5_000, hypotheekgeverTotMs = 10_000, interval = 500, request }: NieuwDossierOpties = {},
): Promise<Ontvangst & { zichtbaar: boolean }> {
  let dossierId: string | null = null
  for (let verlopen = 0; dossierId === null; verlopen += interval) {
    try {
      const antwoord = await api.post<Ontvangst>(dossiersPath, { regiseurId, hypotheekgeverId }, request)
      if (antwoord.verzoekId) return { ...antwoord, zichtbaar: false }
      dossierId = antwoord.dossierId
    } catch (error) {
      const wachten = error instanceof ApiError && error.code === hypotheekgeverOnbekend && verlopen < hypotheekgeverTotMs
      if (!wachten) throw error
      await wacht(interval)
    }
  }

  for (let verlopen = 0; verlopen < zichtbaarTotMs; verlopen += interval) {
    await wacht(interval)
    try {
      await haalDossier(api, dossierId)
      return { dossierId, zichtbaar: true }
    } catch (error) {
      // 404 means "not projected yet"; anything else also just falls back to the live stream.
      if (!(error instanceof ApiError) || error.status !== 404) break
    }
  }
  return { dossierId, zichtbaar: false }
}
