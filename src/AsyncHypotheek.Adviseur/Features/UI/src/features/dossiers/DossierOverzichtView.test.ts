import { flushPromises, mount } from "@vue/test-utils"
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"
import { h } from "vue"
import { createMemoryHistory, createRouter, RouterView } from "vue-router"
import { apiKey } from "@/features/auth/useApi"
import { sessionKey } from "@/features/auth/useSession"
import { eventSourceKey } from "./useDossierStream"
import { FakeEventSource, fakeEventSourceFactory } from "@/test/support/fakeEventSource"
import { aFakeSession } from "@/test/support/fakeSession"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { aDossier, aDossierPagina } from "@/test/support/builders"
import { apiFout, createFakeFetch, json } from "@/test/support/fakeFetch"
import { createTestI18n } from "@/test/support/i18n"

function providers(api: ReturnType<typeof createApiClient>) {
  return {
    [apiKey as symbol]: api,
    [sessionKey as symbol]: aFakeSession(),
    [eventSourceKey as symbol]: fakeEventSourceFactory,
  }
}

async function opzet(pad = "/dossiers") {
  const fake = createFakeFetch()
  const api = createApiClient({ fetch: fake.fetch })
  const router = createRouter({ history: createMemoryHistory(), routes: [...routes] })
  await router.push(pad)
  return { fake, router, api }
}

async function toon(o: Awaited<ReturnType<typeof opzet>>) {
  const wrapper = mount({ render: () => h(RouterView) }, {
    global: { plugins: [o.router, createTestI18n()], provide: providers(o.api) },
  })
  await flushPromises()
  return wrapper
}

const lijst = (url: string) => url.startsWith("/api/dossiers?")

describe("DossierOverzichtView", () => {
  beforeEach(() => {
    vi.useFakeTimers()
    FakeEventSource.reset()
  })
  afterEach(() => vi.useRealTimers())

  it("toont rijen met Dossiernummer, datum en statusbadge", async () => {
    const o = await opzet()
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina([
      aDossier({ status: "OfferteAangevraagd" }),
    ])))
    const wrapper = await toon(o)
    const rij = wrapper.get("[data-testid=dossier-rij]").text()
    expect(rij).toContain("D-2026-0001")
    expect(rij).toContain("Jan Jansen")
    expect(rij).toContain("5 mrt 2026")
    expect(rij).toContain("Offerte aangevraagd")
  })

  it("valt terug op het Dossiernummer bij een lege Hypotheekgever-naam", async () => {
    const o = await opzet()
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina([
      aDossier({ hypotheekgeverNaam: "" }),
    ])))
    const wrapper = await toon(o)
    expect(wrapper.findAll("td")[1]!.text()).toBe("D-2026-0001")
  })

  it("toont skeleton-rijen tijdens het laden", async () => {
    const o = await opzet()
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", () => new Promise<Response>(() => {}))
    const wrapper = mount({ render: () => h(RouterView) }, {
      global: { plugins: [o.router, createTestI18n()], provide: providers(o.api) },
    })
    await flushPromises()
    expect(wrapper.findAll("[data-testid=skeleton-rij]")).toHaveLength(5)
  })

  it("toont de lege staat", async () => {
    const o = await opzet()
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina([])))
    const wrapper = await toon(o)
    expect(wrapper.get("[data-testid=leeg]").text()).toBe("Er zijn nog geen Dossiers.")
  })

  it("toont de lege staat voor een zoekopdracht anders", async () => {
    const o = await opzet("/dossiers?zoek=xyz")
    o.fake.on("GET", "/api/dossiers?zoek=xyz&sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina([])))
    const wrapper = await toon(o)
    expect(wrapper.get("[data-testid=leeg]").text()).toContain("Geen Dossiers gevonden")
  })

  it("toont een Nederlandse fout met opnieuw proberen", async () => {
    const o = await opzet("/dossiers?status=Open")
    o.fake.on(
      "GET",
      "/api/dossiers?sorteer=achternaam&status=Open&pagina=1&grootte=25",
      apiFout("ongeldige_status", 400),
      json(aDossierPagina()),
    )
    const wrapper = await toon(o)
    expect(wrapper.get("[role=alert]").text()).toContain("Ongeldige statusfilter.")
    await wrapper.get("[role=alert] button").trigger("click")
    await flushPromises()
    expect(wrapper.find("[role=alert]").exists()).toBe(false)
    expect(wrapper.findAll("[data-testid=dossier-rij]")).toHaveLength(1)
  })

  it("zoekt met debounce en zet zoek in de URL (ook op Dossiernummer)", async () => {
    const o = await opzet()
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina()))
    o.fake.on("GET", "/api/dossiers?zoek=D-2026&sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina()))
    const wrapper = await toon(o)
    await wrapper.get("#zoek").setValue("D-2026")
    await vi.advanceTimersByTimeAsync(200)
    expect(o.fake.calls.filter((c) => lijst(c.url))).toHaveLength(1)
    await vi.advanceTimersByTimeAsync(150)
    await flushPromises()
    expect(o.router.currentRoute.value.query.zoek).toBe("D-2026")
    expect(o.fake.calls.at(-1)!.url).toBe("/api/dossiers?zoek=D-2026&sorteer=achternaam&pagina=1&grootte=25")
  })

  it("sorteert op Aangemaakt via de kolomkop", async () => {
    const o = await opzet()
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina()))
    o.fake.on("GET", "/api/dossiers?sorteer=aangemaakt&pagina=1&grootte=25", json(aDossierPagina()))
    const wrapper = await toon(o)
    await wrapper.get("[data-testid=sorteer-aangemaakt]").trigger("click")
    await flushPromises()
    expect(o.router.currentRoute.value.query.sorteer).toBe("aangemaakt")
    expect(o.fake.calls.at(-1)!.url).toContain("sorteer=aangemaakt")
  })

  it("filtert op status en begint weer op pagina 1", async () => {
    const o = await opzet("/dossiers?pagina=2")
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=2&grootte=25", json(aDossierPagina([aDossier()], { pagina: 2, totaal: 30 })))
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&status=OfferteAangevraagd&pagina=1&grootte=25", json(aDossierPagina()))
    const wrapper = await toon(o)
    await wrapper.get("#status").setValue("OfferteAangevraagd")
    await flushPromises()
    expect(o.router.currentRoute.value.query).toEqual({ status: "OfferteAangevraagd" })
  })

  it("pagineert met volgende en vorige", async () => {
    const o = await opzet()
    const pagina = (n: number) => json(aDossierPagina([aDossier()], { pagina: n, totaal: 60 }))
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", pagina(1))
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=2&grootte=25", pagina(2))
    const wrapper = await toon(o)
    expect(wrapper.text()).toContain("Pagina 1 van 3")
    await wrapper.get("[data-testid=volgende]").trigger("click")
    await flushPromises()
    expect(o.router.currentRoute.value.query.pagina).toBe("2")
    expect(wrapper.text()).toContain("Pagina 2 van 3")
    await wrapper.get("[data-testid=vorige]").trigger("click")
    await flushPromises()
    expect(o.router.currentRoute.value.query.pagina).toBeUndefined()
  })

  it("negeert ongeldige query-waarden", async () => {
    const o = await opzet("/dossiers?sorteer=x&status=y&pagina=-3")
    o.fake.on("GET", "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25", json(aDossierPagina()))
    const wrapper = await toon(o)
    expect(wrapper.findAll("[data-testid=dossier-rij]")).toHaveLength(1)
  })

  it.each(["click", "enter"])("opent een rij als kindroute met %s en behoudt de query", async (soort) => {
    const o = await opzet("/dossiers?sorteer=aangemaakt")
    o.fake.on("GET", "/api/dossiers?sorteer=aangemaakt&pagina=1&grootte=25", json(aDossierPagina()))
    const wrapper = await toon(o)
    const rij = wrapper.get("[data-testid=dossier-rij]")
    expect(rij.attributes("tabindex")).toBe("0")
    await (soort === "click" ? rij.trigger("click") : rij.trigger("keydown", { key: "Enter" }))
    await flushPromises()
    const nu = o.router.currentRoute.value
    expect(nu.name).toBe("dossier")
    expect(nu.params.id).toBe("22222222-2222-2222-2222-222222222222")
    expect(nu.query.sorteer).toBe("aangemaakt")
  })
})
