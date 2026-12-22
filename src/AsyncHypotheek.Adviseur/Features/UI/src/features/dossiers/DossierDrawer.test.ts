import { flushPromises, mount, type VueWrapper } from "@vue/test-utils"
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"
import { h } from "vue"
import { createMemoryHistory, createRouter, RouterView } from "vue-router"
import { apiKey } from "@/features/auth/useApi"
import { sessionKey } from "@/features/auth/useSession"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { aDossier, aDossierDetail, aDossierEvent, aDossierPagina } from "@/test/support/builders"
import { FakeEventSource, fakeEventSourceFactory } from "@/test/support/fakeEventSource"
import { apiFout, createFakeFetch, json } from "@/test/support/fakeFetch"
import { aFakeSession } from "@/test/support/fakeSession"
import { createTestI18n } from "@/test/support/i18n"
import { eventSourceKey } from "./useDossierStream"

const lijstUrl = "/api/dossiers?sorteer=aangemaakt&pagina=1&grootte=25"
const id = aDossier().dossierId
const detailUrl = `/api/dossiers/${id}`

async function opzet(pad: string, options: { lijst?: Response; detail?: Response; aanvragen?: boolean } = {}) {
  const fake = createFakeFetch()
  fake.on("GET", lijstUrl, options.lijst ?? json(aDossierPagina([aDossier()])))
  fake.on("GET", detailUrl, options.detail ?? json(aDossierDetail()))
  fake.on("GET", "/auth/me", json({}))
  if (options.aanvragen) fake.on("GET", "/api/dossiers/aanvragen", json({ enabled: true }))
  const api = createApiClient({ fetch: fake.fetch })
  const router = createRouter({ history: createMemoryHistory(), routes: [...routes] })
  await router.push(pad)
  const wrapper = mount({ render: () => h(RouterView) }, {
    attachTo: document.body,
    global: {
      plugins: [router, createTestI18n()],
      provide: { [apiKey as symbol]: api, [sessionKey as symbol]: aFakeSession(), [eventSourceKey as symbol]: fakeEventSourceFactory },
    },
  })
  await flushPromises()
  return { fake, router, wrapper }
}

/** Opens the stream the way the browser does and lets the refetch land. */
async function verbind() {
  FakeEventSource.last.open()
  await flushPromises()
}

const drawer = () => document.body.querySelector("[data-testid=drawer]")
const sluit = (w: VueWrapper) => w.unmount()

describe("Dossier-drawer en live updates", () => {
  beforeEach(() => FakeEventSource.reset())
  afterEach(() => (document.body.innerHTML = ""))

  it("opent als kindroute vanuit een rij met Enter en met een klik", async () => {
    const o = await opzet(`/dossiers?sorteer=aangemaakt`)
    expect(drawer()).toBeNull()
    await o.wrapper.get("[data-testid=dossier-rij]").trigger("keydown.enter")
    await flushPromises()
    expect(o.router.currentRoute.value.name).toBe("dossier")
    expect(drawer()?.textContent).toContain("D-2026-0001")

    await o.router.push("/dossiers?sorteer=aangemaakt")
    await flushPromises()
    expect(drawer()).toBeNull()
    await o.wrapper.get("[data-testid=dossier-rij]").trigger("click")
    await flushPromises()
    expect(drawer()).not.toBeNull()
    sluit(o.wrapper)
  })

  it("overleeft een reload op de URL van het Dossier", async () => {
    const o = await opzet(`/dossiers/${id}?sorteer=aangemaakt`)
    const tekst = drawer()?.textContent ?? ""
    expect(tekst).toContain("Jan Jansen")
    expect(tekst).toContain("Anna de Vries")
    expect(o.wrapper.findAll("[data-testid=dossier-rij]")).toHaveLength(1) // the list stays visible
    sluit(o.wrapper)
  })

  it("toont een vriendelijke niet-gevonden-staat bij een 404", async () => {
    const o = await opzet(`/dossiers/${id}?sorteer=aangemaakt`, { detail: apiFout("dossier_niet_gevonden", 404) })
    expect(drawer()?.querySelector("[data-testid=drawer-niet-gevonden]")?.textContent).toContain("bestaat niet")
    sluit(o.wrapper)
  })

  it("sluit met Escape en zet de focus terug op de rij", async () => {
    const o = await opzet(`/dossiers?sorteer=aangemaakt`)
    const rij = o.wrapper.get("[data-testid=dossier-rij]")
    ;(rij.element as HTMLElement).focus()
    await rij.trigger("keydown.enter")
    await flushPromises()
    expect(drawer()).not.toBeNull()

    drawer()!.dispatchEvent(new KeyboardEvent("keydown", { key: "Escape", bubbles: true }))
    await flushPromises()
    expect(o.router.currentRoute.value.name).toBe("dossiers")
    expect(document.activeElement).toBe(rij.element)
    sluit(o.wrapper)
  })

  it("werkt een rij en de open drawer ter plekke bij en laat een oudere versie vallen", async () => {
    const o = await opzet(`/dossiers/${id}?sorteer=aangemaakt`, {
      lijst: json(aDossierPagina([aDossier({ versie: 5 })])),
      detail: json(aDossierDetail({ versie: 5 })),
    })
    await verbind()
    const bron = FakeEventSource.last

    bron.message(aDossierEvent({ dossier: aDossierDetail({ versie: 6, aantalFinancieringen: 4 }), versie: 6 }), "dossier")
    await flushPromises()
    expect(o.wrapper.get("[data-testid=dossier-rij]").classes()).toContain("bg-highlight")
    expect(o.wrapper.findAll("td")[3]!.text()).toBe("4")
    expect(drawer()?.textContent).toContain("4")

    bron.message(aDossierEvent({ dossier: aDossierDetail({ versie: 3, aantalFinancieringen: 9 }), versie: 3 }), "dossier")
    await flushPromises()
    expect(o.wrapper.findAll("td")[3]!.text()).toBe("4")
    sluit(o.wrapper)
  })

  it("verwijdert de rij bij 'verwijderd' en toont een melding in de open drawer", async () => {
    const o = await opzet(`/dossiers/${id}?sorteer=aangemaakt`)
    await verbind()
    FakeEventSource.last.message(aDossierEvent({ type: "verwijderd", versie: 2 }), "dossier")
    await flushPromises()
    expect(o.wrapper.findAll("[data-testid=dossier-rij]")).toHaveLength(0)
    expect(drawer()?.querySelector("[data-testid=drawer-verwijderd]")?.textContent).toContain("niet langer aan u toegewezen")
    sluit(o.wrapper)
  })

  it("vernieuwt de lijst met gekoppelde IDs via de geautoriseerde detailroute na een dossier-event", async () => {
    const eerste = "e281866e-5ecb-4144-8852-3085ab351f84"
    const tweede = "43c59247-1821-43b0-8d0b-a87adc633faf"
    const opties = () => [...(drawer()?.querySelectorAll<HTMLOptionElement>("#gekoppelde-financiering option") ?? [])]
      .map(o => o.value).filter(Boolean)
    const o = await opzet(`/dossiers/${id}?sorteer=aangemaakt`, {
      detail: json(aDossierDetail({ versie: 1, aantalFinancieringen: 1, financieringIds: [eerste] })),
      aanvragen: true,
    })
    try {
      await verbind()
      expect(opties()).toEqual([eerste])
      const bijgewerkt = aDossierDetail({ versie: 2, aantalFinancieringen: 2 })
      o.fake.on("GET", detailUrl, json({ ...bijgewerkt, financieringIds: [eerste, tweede] }))
      FakeEventSource.last.message(aDossierEvent({ dossier: bijgewerkt, versie: 2 }), "dossier")
      await flushPromises()
      expect(opties()).toEqual([eerste, tweede])
      expect(o.fake.count("GET", detailUrl)).toBe(3)
    } finally {
      sluit(o.wrapper)
    }
  })

  it("toont een vernieuw-banner voor een Dossier buiten de pagina en vernieuwt op verzoek", async () => {
    const o = await opzet(`/dossiers?sorteer=aangemaakt`, { lijst: json(aDossierPagina([aDossier({ dossierId: "andere" })])) })
    await verbind()
    FakeEventSource.last.message(aDossierEvent(), "dossier")
    await flushPromises()
    expect(o.wrapper.find("[data-testid=vernieuw-banner]").exists()).toBe(true)
    expect(o.wrapper.findAll("[data-testid=dossier-rij]")).toHaveLength(1) // not reshuffled

    await o.wrapper.get("[data-testid=vernieuw-banner] button").trigger("click")
    await flushPromises()
    expect(o.fake.count("GET", lijstUrl)).toBe(3) // initial, reconnect, manual
    expect(o.wrapper.find("[data-testid=vernieuw-banner]").exists()).toBe(false)
    sluit(o.wrapper)
  })

  it("haalt de lijst en het open Dossier opnieuw op bij elke herverbinding en toont de verbindingsstatus", async () => {
    vi.useFakeTimers()
    try {
      const o = await opzet(`/dossiers/${id}?sorteer=aangemaakt`)
      await verbind()
      expect(o.fake.count("GET", lijstUrl)).toBe(2)
      expect(o.fake.count("GET", detailUrl)).toBe(2)
      expect(o.wrapper.get("[data-testid=verbinding]").text()).toBe("Live")

      FakeEventSource.last.error()
      await flushPromises()
      expect(o.wrapper.get("[data-testid=verbinding]").text()).toContain("opnieuw verbinden")

      await vi.advanceTimersByTimeAsync(1_000)
      await verbind()
      expect(o.fake.count("GET", lijstUrl)).toBe(3)
      expect(o.fake.count("GET", detailUrl)).toBe(3)
      expect(o.wrapper.get("[data-testid=verbinding]").text()).toBe("Live")
      sluit(o.wrapper)
    } finally {
      vi.useRealTimers()
    }
  })
})
