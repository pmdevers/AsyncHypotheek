import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"
import { createApiClient } from "@/lib/api"
import { aDossierDetail, aDossierEvent } from "@/test/support/builders"
import { FakeEventSource, fakeEventSourceFactory } from "@/test/support/fakeEventSource"
import { apiFout, createFakeFetch, json } from "@/test/support/fakeFetch"
import { aFakeSession } from "@/test/support/fakeSession"
import { maakSessiecontrole, useDossierStream } from "./useDossierStream"
import type { DossierEvent } from "./types"

function opzet(controleerSessie: () => Promise<boolean> = async () => true) {
  const stream = useDossierStream({ createEventSource: fakeEventSourceFactory, controleerSessie })
  const events: DossierEvent[] = []
  const volgorde: string[] = []
  stream.context.abonneer((e) => {
    events.push(e)
    volgorde.push(`event:${e.versie}`)
  })
  let afronden: () => void = () => {}
  let hangend = false
  const herlaad = vi.fn(async () => {
    volgorde.push("herlaad:start")
    if (hangend) await new Promise<void>((klaar) => (afronden = klaar))
    volgorde.push("herlaad:klaar")
  })
  stream.context.registreerHerlaad(herlaad)
  return {
    stream, events, volgorde, herlaad,
    laatHerlaadHangen() { hangend = true },
    rondHerlaadAf() { afronden() },
  }
}

describe("useDossierStream", () => {
  beforeEach(() => {
    vi.useFakeTimers()
    FakeEventSource.reset()
  })
  afterEach(() => vi.useRealTimers())

  it("opent de stream en haalt eerst opnieuw op voordat events worden toegepast", async () => {
    const o = opzet()
    o.laatHerlaadHangen()
    o.stream.start()
    expect(FakeEventSource.last.url).toBe("/api/dossiers/stream")
    expect(o.stream.status.value).toBe("verbinden")

    FakeEventSource.last.open()
    FakeEventSource.last.message(aDossierEvent({ versie: 7 }), "dossier") // arrives during the refetch
    expect(o.events).toHaveLength(0)

    o.rondHerlaadAf()
    await vi.advanceTimersByTimeAsync(0)
    expect(o.volgorde).toEqual(["herlaad:start", "herlaad:klaar", "event:7"])
    expect(o.stream.status.value).toBe("verbonden")

    FakeEventSource.last.message(aDossierEvent({ versie: 8 }), "dossier")
    expect(o.events.map((e) => e.versie)).toEqual([7, 8])
    o.stream.stop()
  })

  it("negeert commentaarframes en ongeldige data", async () => {
    const o = opzet()
    o.stream.start()
    FakeEventSource.last.open()
    await vi.advanceTimersByTimeAsync(0)
    FakeEventSource.last.message("geen json", "dossier")
    FakeEventSource.last.message({ onzin: true }, "dossier")
    FakeEventSource.last.message(": heartbeat") // a comment never surfaces as "dossier"; a stray message is not ours
    expect(o.events).toHaveLength(0)
    o.stream.stop()
  })

  it("toont de verbindingsstatus bij een fout, controleert de sessie en verbindt opnieuw na een backoff", async () => {
    const controleer = vi.fn(async () => true)
    const o = opzet(controleer)
    o.stream.start()
    FakeEventSource.last.open()
    await vi.advanceTimersByTimeAsync(0)

    FakeEventSource.last.error()
    expect(FakeEventSource.instances[0]!.closed).toBe(true)
    expect(o.stream.status.value).toBe("opnieuw")
    expect(FakeEventSource.instances).toHaveLength(1)

    await vi.advanceTimersByTimeAsync(1_000)
    expect(controleer).toHaveBeenCalledOnce()
    expect(FakeEventSource.instances).toHaveLength(2)

    FakeEventSource.last.open()
    await vi.advanceTimersByTimeAsync(0)
    expect(o.herlaad).toHaveBeenCalledTimes(2) // refetch on every (re)connect
    expect(o.stream.status.value).toBe("verbonden")
    o.stream.stop()
  })

  it("wordt 'verbroken' na drie mislukte pogingen en herstelt met de handmatige knop", async () => {
    const o = opzet()
    o.stream.start()
    for (let i = 0; i < 3; i++) {
      FakeEventSource.last.error()
      await vi.advanceTimersByTimeAsync(30_000)
    }
    expect(o.stream.status.value).toBe("verbroken")
    const aantal = FakeEventSource.instances.length

    o.stream.opnieuw()
    await vi.advanceTimersByTimeAsync(0)
    expect(FakeEventSource.instances).toHaveLength(aantal + 1)
    expect(o.stream.status.value).toBe("verbinden")
    o.stream.stop()
  })

  it("verbindt niet opnieuw als de sessie dood is", async () => {
    const o = opzet(async () => false)
    o.stream.start()
    FakeEventSource.last.error()
    await vi.advanceTimersByTimeAsync(60_000)
    expect(FakeEventSource.instances).toHaveLength(1)
    expect(o.stream.status.value).toBe("verbroken")
  })

  it("haalt opnieuw op als de tab na meer dan 60 seconden weer zichtbaar wordt", async () => {
    const o = opzet()
    o.stream.start()
    FakeEventSource.last.open()
    await vi.advanceTimersByTimeAsync(0)
    expect(o.herlaad).toHaveBeenCalledTimes(1)

    const zichtbaarheid = vi.spyOn(document, "visibilityState", "get")
    zichtbaarheid.mockReturnValue("hidden")
    document.dispatchEvent(new Event("visibilitychange"))
    await vi.advanceTimersByTimeAsync(61_000)
    zichtbaarheid.mockReturnValue("visible")
    document.dispatchEvent(new Event("visibilitychange"))
    await vi.advanceTimersByTimeAsync(0)
    expect(o.herlaad).toHaveBeenCalledTimes(2)
    zichtbaarheid.mockRestore()
    o.stream.stop()
  })

  it("sluit de bron bij stop", () => {
    const o = opzet()
    o.stream.start()
    o.stream.stop()
    expect(FakeEventSource.last.closed).toBe(true)
  })
})

describe("maakSessiecontrole", () => {
  it("geeft true als /auth/me lukt", async () => {
    const fake = createFakeFetch()
    fake.on("GET", "/auth/me", json({}))
    const session = aFakeSession()
    expect(await maakSessiecontrole(createApiClient({ fetch: fake.fetch }), session)()).toBe(true)
    expect(session.verlopenAantal).toBe(0)
  })

  it("geeft false en stuurt naar login als de sessie dood is", async () => {
    const fake = createFakeFetch()
    fake.on("GET", "/auth/me", apiFout("token_verlopen", 401))
    fake.on("POST", "/auth/refresh", apiFout("sessie_verlopen", 401))
    fake.on("GET", "/auth/antiforgery/token", new Response("t"))
    const session = aFakeSession()
    expect(await maakSessiecontrole(createApiClient({ fetch: fake.fetch }), session)()).toBe(false)
    expect(session.verlopenAantal).toBe(1)
  })

  it("blijft proberen bij een netwerkfout", async () => {
    const fetch = (async () => { throw new TypeError("netwerk") }) as typeof globalThis.fetch
    const session = aFakeSession()
    expect(await maakSessiecontrole(createApiClient({ fetch }), session)()).toBe(true)
    expect(session.verlopenAantal).toBe(0)
  })
})
