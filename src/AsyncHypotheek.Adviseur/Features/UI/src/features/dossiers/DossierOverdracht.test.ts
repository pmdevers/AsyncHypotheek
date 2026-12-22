import { flushPromises, mount, type VueWrapper } from "@vue/test-utils"
import { afterEach, describe, expect, it, vi } from "vitest"
import { h } from "vue"
import { createMemoryHistory, createRouter, RouterView } from "vue-router"
import { apiKey } from "@/features/auth/useApi"
import { sessionKey } from "@/features/auth/useSession"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { aDossier, aDossierDetail, aDossierPagina, aSessie } from "@/test/support/builders"
import { FakeEventSource, fakeEventSourceFactory } from "@/test/support/fakeEventSource"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { aFakeSession } from "@/test/support/fakeSession"
import { createTestI18n } from "@/test/support/i18n"
import { eventSourceKey } from "./useDossierStream"

const id = aDossier().dossierId
const lijstUrl = "/api/dossiers?sorteer=aangemaakt&pagina=1&grootte=25"
const ikId = aSessie().subjectId
const piet = { id: "44444444-4444-4444-4444-444444444444", naam: "Piet Pieters" }
const medewerkers = [{ id: ikId, naam: "Anna de Vries" }, piet]

async function opzet(overdracht: Response = json({ dossierId: id, regiseurId: piet.id }, 202)) {
  FakeEventSource.reset()
  const fake = createFakeFetch()
  fake.on("GET", lijstUrl, json(aDossierPagina([aDossier()])))
  fake.on("GET", `/api/dossiers/${id}`, json(aDossierDetail()))
  fake.on("GET", "/api/medewerkers", json(medewerkers))
  fake.on("GET", "/api/medewerkers?zoek=pie", json([piet]))
  fake.on("GET", "/auth/antiforgery/token", text("token"))
  fake.on("POST", `/api/dossiers/${id}/regiseur`, overdracht)
  const router = createRouter({ history: createMemoryHistory(), routes: [...routes] })
  await router.push(`/dossiers/${id}?sorteer=aangemaakt`)
  const wrapper = mount({ render: () => h(RouterView) }, {
    attachTo: document.body,
    global: {
      plugins: [router, createTestI18n()],
      provide: {
        [apiKey as symbol]: createApiClient({ fetch: fake.fetch }),
        [sessionKey as symbol]: aFakeSession(),
        [eventSourceKey as symbol]: fakeEventSourceFactory,
      },
    },
  })
  await flushPromises()
  return { fake, router, wrapper }
}

const q = <T extends Element = HTMLElement>(sel: string) => document.body.querySelector<T>(sel)
const klik = async (sel: string) => {
  q(sel)!.click()
  await flushPromises()
}
const kies = async (naam: string) => {
  const knop = [...document.body.querySelectorAll<HTMLElement>("[data-testid=overdracht-kandidaat]")].find((k) => k.textContent?.includes(naam))!
  knop.click()
  await flushPromises()
}
const sluit = (w: VueWrapper) => w.unmount()

describe("Dossier overdragen", () => {
  afterEach(() => {
    vi.useRealTimers()
    document.body.innerHTML = ""
  })

  it("toont een zoekbare lijst zonder de huidige Regiseur", async () => {
    const o = await opzet()
    await klik("[data-testid=overdragen]")
    const namen = [...document.body.querySelectorAll("[data-testid=overdracht-kandidaat]")].map((k) => k.textContent?.trim())
    expect(namen).toEqual(["Piet Pieters"])
    sluit(o.wrapper)
  })

  it("zoekt met vertraging op naam", async () => {
    const o = await opzet()
    await klik("[data-testid=overdragen]")
    vi.useFakeTimers()
    const invoer = q<HTMLInputElement>("#overdracht-zoek")!
    invoer.value = "pie"
    invoer.dispatchEvent(new Event("input"))
    await vi.advanceTimersByTimeAsync(300)
    vi.useRealTimers()
    await flushPromises()
    expect(o.fake.count("GET", "/api/medewerkers?zoek=pie")).toBe(1)
    sluit(o.wrapper)
  })

  it("vraagt eerst om bevestiging en verstuurt dan, sluit de drawer en meldt op het overzicht", async () => {
    const o = await opzet()
    await klik("[data-testid=overdragen]")
    await kies("Piet")
    expect(q("[data-testid=overdracht-bevestiging]")?.textContent).toContain("Piet Pieters")
    expect(o.fake.calls.some((c) => c.method === "POST" && c.url.endsWith("/regiseur"))).toBe(false)

    await klik("[data-testid=overdracht-bevestig]")
    const post = o.fake.calls.find((c) => c.method === "POST" && c.url === `/api/dossiers/${id}/regiseur`)!
    expect(JSON.parse(post.body!)).toEqual({ regiseurId: piet.id })
    expect(o.router.currentRoute.value.name).toBe("dossiers")
    expect(q("[data-testid=drawer]")).toBeNull()
    expect(o.wrapper.get("[data-testid=overdracht-melding]").text()).toContain("overgedragen aan Piet Pieters")
    sluit(o.wrapper)
  })

  it.each([
    [404, "dossier_niet_gevonden", "Dossier niet gevonden."],
    [400, "regiseur_onbekend", "bestaat niet (meer)"],
  ])("toont een Nederlandse melding bij %s %s en blijft in de drawer", async (status, code, tekst) => {
    const o = await opzet(apiFout(code, status))
    await klik("[data-testid=overdragen]")
    await kies("Piet")
    await klik("[data-testid=overdracht-bevestig]")
    expect(q("[data-testid=overdracht-fout]")?.textContent).toContain(tekst)
    expect(o.router.currentRoute.value.name).toBe("dossier")
    expect(o.wrapper.find("[data-testid=overdracht-melding]").exists()).toBe(false)
    sluit(o.wrapper)
  })

  it("laat terug naar de keuze gaan zonder te versturen", async () => {
    const o = await opzet()
    await klik("[data-testid=overdragen]")
    await kies("Piet")
    const terug = [...document.body.querySelectorAll<HTMLElement>("[data-testid=overdracht] button")].find((b) => b.textContent?.includes("Terug"))!
    terug.click()
    await flushPromises()
    expect(q("[data-testid=overdracht-resultaten]")).not.toBeNull()
    expect(o.fake.calls.some((c) => c.method === "POST" && c.url.endsWith("/regiseur"))).toBe(false)
    sluit(o.wrapper)
  })
})
