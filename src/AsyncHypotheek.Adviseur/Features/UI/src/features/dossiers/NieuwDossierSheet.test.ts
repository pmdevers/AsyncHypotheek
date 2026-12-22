import { flushPromises, mount } from "@vue/test-utils"
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"
import { h } from "vue"
import { createMemoryHistory, createRouter, RouterView } from "vue-router"
import { apiKey } from "@/features/auth/useApi"
import { sessionKey } from "@/features/auth/useSession"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { aDossier, aDossierDetail, aDossierPagina } from "@/test/support/builders"
import { FakeEventSource, fakeEventSourceFactory } from "@/test/support/fakeEventSource"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { aFakeSession } from "@/test/support/fakeSession"
import { createTestI18n } from "@/test/support/i18n"
import { eventSourceKey } from "./useDossierStream"

const lijstUrl = "/api/dossiers?sorteer=achternaam&pagina=1&grootte=25"
const ik = "11111111-1111-1111-1111-111111111111"
const hypotheekgever = { id: "33333333-3333-3333-3333-333333333333", naam: "Jan Jansen" }
const nieuweId = "55555555-5555-5555-5555-555555555555"
const dossierId = "44444444-4444-4444-4444-444444444444"

async function opzet() {
  const fake = createFakeFetch()
  fake.on("GET", lijstUrl, json(aDossierPagina([aDossier()])))
  fake.on("GET", "/auth/antiforgery/token", text("token"))
  fake.on("GET", "/auth/me", json({}))
  fake.on("GET", "/api/hypotheekgevers?zoek=", json([hypotheekgever]))
  fake.on("GET", "/api/medewerkers?zoek=", json([{ id: ik, naam: "Anna de Vries" }, { id: "22", naam: "Piet Bakker" }]))
  const api = createApiClient({ fetch: fake.fetch })
  const router = createRouter({ history: createMemoryHistory(), routes: [...routes] })
  await router.push("/dossiers")
  const wrapper = mount({ render: () => h(RouterView) }, {
    attachTo: document.body,
    global: {
      plugins: [router, createTestI18n()],
      provide: { [apiKey as symbol]: api, [sessionKey as symbol]: aFakeSession({ subjectId: ik, name: "Anna de Vries" }), [eventSourceKey as symbol]: fakeEventSourceFactory },
    },
  })
  await flushPromises()
  return { fake, router, wrapper }
}

const sheet = () => document.body.querySelector("[data-testid=nieuw-dossier]")
const veld = (id: string) => document.body.querySelector<HTMLInputElement>(`#${id}`)!
const klik = (selector: string) => document.body.querySelector<HTMLElement>(selector)!.click()

async function typ(id: string, waarde: string) {
  const input = veld(id)
  input.value = waarde
  input.dispatchEvent(new Event("input", { bubbles: true }))
  await flushPromises()
}

async function openen(o: Awaited<ReturnType<typeof opzet>>) {
  await o.wrapper.get("[data-testid=nieuw-dossier-knop]").trigger("click")
  await flushPromises()
}

/** Advances fake time in steps so each awaited poll interval resolves. */
async function tijd(ms: number) {
  for (let i = 0; i < ms / 100; i++) {
    await vi.advanceTimersByTimeAsync(100)
    await flushPromises()
  }
}

describe("NieuwDossierSheet", () => {
  beforeEach(() => {
    // Only timers: faking Date would make Vue drop synthetic events (their timeStamp predates the listener).
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] })
    FakeEventSource.reset()
  })
  afterEach(() => {
    vi.useRealTimers()
    document.body.innerHTML = ""
  })

  it("opent vanaf de knop met de ingelogde Medewerker als Regiseur", async () => {
    const o = await opzet()
    expect(sheet()).toBeNull()
    await openen(o)
    expect(sheet()).not.toBeNull()
    expect(veld("nieuw-regiseur").value).toBe("Anna de Vries")
    expect(document.body.querySelector<HTMLButtonElement>("[data-testid=aanmaken]")!.disabled).toBe(true)
  })

  it("zoekt Hypotheekgevers met debounce", async () => {
    const o = await opzet()
    o.fake.on("GET", "/api/hypotheekgevers?zoek=Jan", json([hypotheekgever]))
    await openen(o)
    o.fake.calls.length = 0
    await typ("nieuw-hypotheekgever", "J")
    await typ("nieuw-hypotheekgever", "Jan")
    await vi.advanceTimersByTimeAsync(299)
    expect(o.fake.count("GET", "/api/hypotheekgevers?zoek=Jan")).toBe(0)
    await vi.advanceTimersByTimeAsync(2)
    await flushPromises()
    expect(o.fake.count("GET", "/api/hypotheekgevers?zoek=Jan")).toBe(1)
    expect(o.fake.count("GET", "/api/hypotheekgevers?zoek=J")).toBe(0)
  })

  it("maakt een Dossier voor een bestaande Hypotheekgever en opent de drawer", async () => {
    const o = await opzet()
    o.fake.on("POST", "/api/dossiers", json({ dossierId }, 202))
    o.fake.on("GET", `/api/dossiers/${dossierId}`, json(aDossierDetail({ dossierId })))
    await openen(o)
    veld("nieuw-hypotheekgever").dispatchEvent(new FocusEvent("focus"))
    await flushPromises()
    document.body.querySelector("[data-testid=kies-optie]")!.dispatchEvent(new MouseEvent("mousedown", { bubbles: true, cancelable: true }))
    await flushPromises()
    klik("[data-testid=aanmaken]")
    await tijd(1_000)
    const post = o.fake.calls.find((c) => c.method === "POST" && c.url === "/api/dossiers")!
    expect(JSON.parse(post.body!)).toEqual({ regiseurId: ik, hypotheekgeverId: hypotheekgever.id })
    expect(o.fake.count("POST", "/api/hypotheekgevers")).toBe(0)
    expect(o.router.currentRoute.value.path).toBe(`/dossiers/${dossierId}`)
    expect(sheet()).toBeNull()
  })

  it("maakt eerst een nieuwe Hypotheekgever en probeert het Dossier opnieuw tot die zichtbaar is", async () => {
    const o = await opzet()
    o.fake.on("POST", "/api/hypotheekgevers", json({ hypotheekgeverId: nieuweId }, 202))
    o.fake.on("POST", "/api/dossiers", apiFout("hypotheekgever_onbekend", 400), json({ dossierId }, 202))
    o.fake.on("GET", `/api/dossiers/${dossierId}`, json(aDossierDetail({ dossierId })))
    await openen(o)
    klik("[data-testid=nieuwe-hypotheekgever]")
    await flushPromises()
    await typ("nieuw-voornaam", " Kees ")
    await typ("nieuw-achternaam", "Bakker")
    klik("[data-testid=aanmaken]")
    await tijd(2_000)
    const volgorde = o.fake.calls.filter((c) => c.method === "POST" && c.url.startsWith("/api/")).map((c) => c.url)
    expect(volgorde).toEqual(["/api/hypotheekgevers", "/api/dossiers", "/api/dossiers"])
    const hg = o.fake.calls.find((c) => c.url === "/api/hypotheekgevers" && c.method === "POST")!
    expect(JSON.parse(hg.body!)).toEqual({ voornaam: "Kees", achternaam: "Bakker" })
    expect(JSON.parse(o.fake.calls.filter((c) => c.url === "/api/dossiers" && c.method === "POST")[1]!.body!).hypotheekgeverId).toBe(nieuweId)
    expect(o.router.currentRoute.value.path).toBe(`/dossiers/${dossierId}`)
  })

  it("toont 'wordt aangemaakt' als het Dossier na 5 s niet zichtbaar is", async () => {
    const o = await opzet()
    o.fake.on("POST", "/api/hypotheekgevers", json({ hypotheekgeverId: nieuweId }, 202))
    o.fake.on("POST", "/api/dossiers", json({ dossierId }, 202))
    o.fake.on("GET", `/api/dossiers/${dossierId}`, apiFout("dossier_niet_gevonden", 404))
    await openen(o)
    klik("[data-testid=nieuwe-hypotheekgever]")
    await flushPromises()
    await typ("nieuw-voornaam", "Kees")
    await typ("nieuw-achternaam", "Bakker")
    klik("[data-testid=aanmaken]")
    await tijd(6_000)
    expect(document.body.querySelector("[data-testid=wordt-aangemaakt]")!.textContent).toContain("wordt aangemaakt")
    expect(o.router.currentRoute.value.path).toBe("/dossiers")
  })

  it("toont een foutmelding bij regiseur_onbekend en hergebruikt een al gemaakte Hypotheekgever", async () => {
    const o = await opzet()
    o.fake.on("POST", "/api/hypotheekgevers", json({ hypotheekgeverId: nieuweId }, 202))
    o.fake.on("POST", "/api/dossiers", apiFout("regiseur_onbekend", 400), json({ dossierId }, 202))
    o.fake.on("GET", `/api/dossiers/${dossierId}`, json(aDossierDetail({ dossierId })))
    await openen(o)
    klik("[data-testid=nieuwe-hypotheekgever]")
    await flushPromises()
    await typ("nieuw-voornaam", "Kees")
    await typ("nieuw-achternaam", "Bakker")
    klik("[data-testid=aanmaken]")
    await tijd(500)
    expect(document.body.querySelector("[data-testid=nieuw-fout]")!.textContent).toContain("Deze Medewerker bestaat niet (meer)")
    klik("[data-testid=aanmaken]")
    await tijd(1_000)
    expect(o.fake.count("POST", "/api/hypotheekgevers")).toBe(1)
    expect(o.router.currentRoute.value.path).toBe(`/dossiers/${dossierId}`)
  })

  it("kiest een andere Regiseur uit de Medewerker-lijst", async () => {
    const o = await opzet()
    await openen(o)
    veld("nieuw-regiseur").dispatchEvent(new FocusEvent("focus"))
    await flushPromises()
    const opties = [...document.body.querySelectorAll("#nieuw-regiseur-lijst [data-testid=kies-optie]")]
    expect(opties.map((x) => x.textContent!.trim())).toEqual(["Anna de Vries", "Piet Bakker"])
    opties[1]!.dispatchEvent(new MouseEvent("mousedown", { bubbles: true, cancelable: true }))
    await flushPromises()
    expect(veld("nieuw-regiseur").value).toBe("Piet Bakker")
  })

  it("heeft toegankelijke combobox-attributen", async () => {
    const o = await opzet()
    await openen(o)
    const input = veld("nieuw-hypotheekgever")
    expect(input.getAttribute("role")).toBe("combobox")
    expect(input.getAttribute("aria-controls")).toBe("nieuw-hypotheekgever-lijst")
    expect(document.body.querySelector("label[for=nieuw-hypotheekgever]")!.textContent).toBe("Hypotheekgever")
  })
})
