import { inject, ref, type InjectionKey } from "vue"
import { ApiError, mePath, type ApiClient } from "@/lib/api"
import type { Session } from "@/features/auth/useSession"
import { dossierStreamPath } from "./api"
import type { DossierEvent } from "./types"

export type Verbindingsstatus = "verbinden" | "verbonden" | "opnieuw" | "verbroken"
export type EventSourceFactory = (url: string) => EventSource

export const eventSourceKey: InjectionKey<EventSourceFactory> = Symbol("eventSource")

export function useEventSourceFactory(): EventSourceFactory {
  return inject(eventSourceKey, (url) => new EventSource(url, { withCredentials: true }))
}

/** What the overview shares with the drawer: one connection per tab. */
export interface DossierStreamContext {
  /** Called for every event after the refetch of a (re)connect landed, in arrival order. */
  abonneer(handler: (event: DossierEvent) => void): () => void
  /** Registered refetchers run on every (re)connect; events are held back until all have landed. */
  registreerHerlaad(herlaad: () => Promise<void>): () => void
}

export const dossierStreamKey: InjectionKey<DossierStreamContext> = Symbol("dossierStream")

export interface DossierStreamOptions {
  createEventSource: EventSourceFactory
  /** false when the session is dead (the user goes to login: stop); network trouble must resolve true. */
  controleerSessie: () => Promise<boolean>
  /** Reconnect delays in ms; the last one repeats. */
  vertragingen?: readonly number[]
  /** After this many failed attempts the state becomes "verbroken" with a manual reconnect. */
  maxPogingen?: number
  /** A tab that was hidden longer than this refetches when it becomes visible again. */
  verborgenGrensMs?: number
}

const standaardVertragingen = [1_000, 2_000, 4_000, 8_000, 16_000, 30_000]

/** Probes GET /auth/me: the API client refreshes the access token itself; a 401 left over means the session is dead. */
export function maakSessiecontrole(api: ApiClient, session: Pick<Session, "verlopen">) {
  return async () => {
    try {
      await api.get(mePath)
      return true
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        session.verlopen()
        return false
      }
      return true
    }
  }
}

function leesEvent(data: unknown): DossierEvent | null {
  if (typeof data !== "string") return null
  try {
    const event = JSON.parse(data) as Partial<DossierEvent> | null
    if (!event || typeof event.dossierId !== "string" || typeof event.versie !== "number") return null
    if (event.type !== "bijgewerkt" && event.type !== "verwijderd") return null
    return { type: event.type, dossierId: event.dossierId, versie: event.versie, dossier: event.dossier ?? null }
  } catch {
    return null
  }
}

/**
 * One native EventSource on the Dossier stream with refetch-then-apply (ADR 0009: SSE has no history).
 * EventSource cannot refresh auth, so on every error the source is closed, the session checked and a new one
 * opened after a backoff. Call `start()` on mount and `stop()` on unmount.
 */
export function useDossierStream(options: DossierStreamOptions) {
  const vertragingen = options.vertragingen ?? standaardVertragingen
  const maxPogingen = options.maxPogingen ?? 3
  const verborgenGrensMs = options.verborgenGrensMs ?? 60_000

  const status = ref<Verbindingsstatus>("verbinden")
  const handlers = new Set<(event: DossierEvent) => void>()
  const herladers = new Set<() => Promise<void>>()

  let bron: EventSource | null = null
  let actief = false
  let gesynchroniseerd = false
  let buffer: DossierEvent[] = []
  let generatie = 0
  let pogingen = 0
  let timer: ReturnType<typeof setTimeout> | undefined
  let verborgenSinds: number | null = null

  const context: DossierStreamContext = {
    abonneer(handler) {
      handlers.add(handler)
      return () => void handlers.delete(handler)
    },
    registreerHerlaad(herlaad) {
      herladers.add(herlaad)
      return () => void herladers.delete(herlaad)
    },
  }

  function pasToe(event: DossierEvent) {
    for (const handler of [...handlers]) handler(event)
  }

  async function synchroniseer(huidige: EventSource) {
    const mijn = ++generatie
    gesynchroniseerd = false
    try {
      await Promise.all([...herladers].map((herlaad) => herlaad()))
    } catch {
      if (mijn === generatie && bron === huidige) bijFout(huidige)
      return
    }
    if (mijn !== generatie || bron !== huidige) return
    gesynchroniseerd = true
    const wachtend = buffer
    buffer = []
    for (const event of wachtend) pasToe(event)
    pogingen = 0
    status.value = "verbonden"
  }

  function verbind() {
    clearTimeout(timer)
    if (!actief) return
    bron?.close()
    gesynchroniseerd = false
    buffer = []
    const nieuw = options.createEventSource(dossierStreamPath)
    bron = nieuw
    nieuw.addEventListener("open", () => {
      if (bron === nieuw) void synchroniseer(nieuw)
    })
    nieuw.addEventListener("dossier", (e) => {
      if (bron !== nieuw) return
      const event = leesEvent((e as MessageEvent).data)
      if (!event) return
      if (gesynchroniseerd) pasToe(event)
      else buffer.push(event)
    })
    nieuw.addEventListener("error", () => {
      if (bron === nieuw) bijFout(nieuw)
    })
  }

  function bijFout(huidige: EventSource) {
    huidige.close()
    bron = null
    gesynchroniseerd = false
    generatie++
    pogingen++
    status.value = pogingen >= maxPogingen ? "verbroken" : "opnieuw"
    const vertraging = vertragingen[Math.min(pogingen - 1, vertragingen.length - 1)]!
    clearTimeout(timer)
    timer = setTimeout(() => void herverbind(), vertraging)
  }

  async function herverbind() {
    if (!actief) return
    const doorgaan = await options.controleerSessie()
    if (!actief) return
    if (!doorgaan) {
      status.value = "verbroken"
      return
    }
    verbind()
  }

  function bijZichtbaarheid() {
    if (typeof document === "undefined") return
    if (document.visibilityState === "hidden") {
      verborgenSinds ??= Date.now()
      return
    }
    const sinds = verborgenSinds
    verborgenSinds = null
    if (sinds !== null && Date.now() - sinds > verborgenGrensMs && bron && gesynchroniseerd) void synchroniseer(bron)
  }

  function start() {
    if (actief) return
    actief = true
    pogingen = 0
    status.value = "verbinden"
    document.addEventListener("visibilitychange", bijZichtbaarheid)
    verbind()
  }

  function stop() {
    actief = false
    clearTimeout(timer)
    generatie++
    bron?.close()
    bron = null
    document.removeEventListener("visibilitychange", bijZichtbaarheid)
  }

  /** Manual retry from the "verbroken" state. */
  function opnieuw() {
    if (!actief) return
    pogingen = 0
    status.value = "verbinden"
    void herverbind()
  }

  return { status, context, start, stop, opnieuw }
}
