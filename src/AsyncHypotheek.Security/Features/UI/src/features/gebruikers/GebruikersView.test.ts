import { flushPromises, mount, type VueWrapper } from "@vue/test-utils"
import { afterEach, describe, expect, it, vi } from "vitest"
import { createApiClient } from "@/lib/api"
import { apiFout, createFakeFetch, json, noContent, text } from "@/test/support/fakeFetch"
import { aGebruiker, aSessie, eigenId } from "@/test/support/builders"
import { createTestI18n } from "@/test/support/i18n"
import { apiKey } from "@/features/auth/useApi"
import { createSession, sessionKey } from "@/features/auth/useSession"
import GebruikersView from "./GebruikersView.vue"
import type { Gebruiker } from "./types"

const lijst = "/auth/gebruikers?skip=0&take=25"

async function opzet(items: Gebruiker[]) {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("xsrf"))
  fake.on("GET", "/auth/me", json(aSessie()))
  fake.on("GET", lijst, json({ items, total: items.length }))
  const api = createApiClient({ fetch: fake.fetch })
  const session = createSession({ api, naarLogin: () => {} })
  await session.laad()
  const wrapper = mount(GebruikersView, {
    global: { plugins: [createTestI18n()], provide: { [apiKey as symbol]: api, [sessionKey as symbol]: session } },
  })
  await flushPromises()
  return { fake, wrapper }
}

type Zoekbaar = Pick<VueWrapper, "get" | "findAll">
const rij = (wrapper: Zoekbaar, email: string) => wrapper.get(`[data-testid="gebruiker-${email}"]`)
const knop = (wrapper: Zoekbaar, naam: string) =>
  wrapper.findAll("button").find((b) => b.text() === naam || b.attributes("aria-label") === naam)!

afterEach(() => vi.unstubAllGlobals())

describe("GebruikersView", () => {
  it("toont Gebruikers met rollen en status", async () => {
    const actief = aGebruiker({ email: "a@example.nl", roles: ["Klant", "Adviseur"] })
    const inactief = aGebruiker({ email: "b@example.nl", status: "Gedeactiveerd" })
    const { wrapper } = await opzet([actief, inactief])
    expect(rij(wrapper, "a@example.nl").text()).toContain("Actief")
    expect(rij(wrapper, "a@example.nl").findAll("button[aria-pressed=true]").map((b) => b.text())).toEqual(["Klant", "Adviseur"])
    expect(rij(wrapper, "b@example.nl").text()).toContain("Inactief")
  })

  it("zoekt op e-mailadres via de server", async () => {
    const { fake, wrapper } = await opzet([aGebruiker({ email: "a@example.nl" }), aGebruiker({ email: "b@example.nl" })])
    fake.on("GET", "/auth/gebruikers?skip=0&take=25&zoek=b%40", json({ items: [aGebruiker({ email: "b@example.nl" })], total: 1 }))
    await wrapper.get("#zoek").setValue(" b@ ")
    await wrapper.get("form[role=search]").trigger("submit")
    await flushPromises()
    expect(wrapper.find('[data-testid="gebruiker-a@example.nl"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="gebruiker-b@example.nl"]').exists()).toBe(true)
  })

  it("wijst een rol toe en verwijdert een rol", async () => {
    const g = aGebruiker({ email: "a@example.nl", roles: ["Klant", "Adviseur"] })
    const { fake, wrapper } = await opzet([g])
    fake.on("PUT", `/auth/gebruikers/${g.subjectId}/rollen/Acceptant`, new Response(null, { status: 202 }))
    fake.on("DELETE", `/auth/gebruikers/${g.subjectId}/rollen/Klant`, new Response(null, { status: 202 }))

    await knop(rij(wrapper, "a@example.nl"), "Rol Acceptant toewijzen aan a@example.nl").trigger("click")
    await flushPromises()
    await knop(rij(wrapper, "a@example.nl"), "Rol Klant verwijderen van a@example.nl").trigger("click")
    await flushPromises()

    expect(fake.count("PUT", `/auth/gebruikers/${g.subjectId}/rollen/Acceptant`)).toBe(1)
    expect(fake.count("DELETE", `/auth/gebruikers/${g.subjectId}/rollen/Klant`)).toBe(1)
    expect(rij(wrapper, "a@example.nl").findAll("button[aria-pressed=true]").map((b) => b.text())).toEqual(["Adviseur", "Acceptant"])
  })

  it("verwijdert de laatste rol niet en toont de melding zonder verzoek", async () => {
    const g = aGebruiker({ email: "a@example.nl", roles: ["Klant"] })
    const { fake, wrapper } = await opzet([g])
    await knop(rij(wrapper, "a@example.nl"), "Rol Klant verwijderen van a@example.nl").trigger("click")
    await flushPromises()
    expect(fake.calls.some((c) => c.method === "DELETE")).toBe(false)
    expect(wrapper.get("[role=alert]").text()).toBe("Een Gebruiker houdt minimaal één rol.")
  })

  it("toont voor een foutcode van de server een Nederlandse melding, nooit de servertekst", async () => {
    const g = aGebruiker({ email: "a@example.nl", roles: ["Klant", "Adviseur"] })
    const { fake, wrapper } = await opzet([g])
    fake.on("DELETE", `/auth/gebruikers/${g.subjectId}/rollen/Klant`, json({ code: "laatste_rol", message: "SERVERTEKST" }, 409))
    await knop(rij(wrapper, "a@example.nl"), "Rol Klant verwijderen van a@example.nl").trigger("click")
    await flushPromises()
    expect(wrapper.get("[role=alert]").text()).toBe("Een Gebruiker houdt minimaal één rol.")
    expect(wrapper.text()).not.toContain("SERVERTEKST")
    expect(rij(wrapper, "a@example.nl").findAll("button[aria-pressed=true]")).toHaveLength(2)
  })

  it("toont de Hoofdbeheerder en het eigen account alleen-lezen", async () => {
    const systeem = aGebruiker({ email: "hoofd@example.nl", roles: ["Beheerder"], isSystem: true })
    const eigen = aGebruiker({ subjectId: eigenId, email: "beheer@example.nl", roles: ["Beheerder", "Adviseur"] })
    const { wrapper } = await opzet([systeem, eigen])
    expect(rij(wrapper, "hoofd@example.nl").text()).toContain("Systeem")
    for (const email of ["hoofd@example.nl", "beheer@example.nl"]) {
      expect(rij(wrapper, email).findAll("button")).toHaveLength(0)
    }
    expect(rij(wrapper, "beheer@example.nl").text()).toContain("Adviseur")
  })

  it("deactiveert en heractiveert een Gebruiker", async () => {
    const g = aGebruiker({ email: "a@example.nl" })
    const { fake, wrapper } = await opzet([g])
    fake.on("POST", `/auth/gebruikers/${g.subjectId}/deactiveren`, new Response(null, { status: 202 }))
    fake.on("POST", `/auth/gebruikers/${g.subjectId}/activeren`, new Response(null, { status: 202 }))

    await knop(rij(wrapper, "a@example.nl"), "Deactiveren").trigger("click")
    await flushPromises()
    expect(rij(wrapper, "a@example.nl").text()).toContain("Inactief")

    await knop(rij(wrapper, "a@example.nl"), "Heractiveren").trigger("click")
    await flushPromises()
    expect(rij(wrapper, "a@example.nl").text()).toContain("Actief")
    expect(fake.count("POST", `/auth/gebruikers/${g.subjectId}/activeren`)).toBe(1)
  })

  it("maakt een Gebruiker aan en toont de eenmalige uitnodigingslink met kopieerknop", async () => {
    const { fake, wrapper } = await opzet([])
    const nieuw = aGebruiker({ email: "nieuw@example.nl" })
    fake.on("POST", "/auth/gebruikers", json({
      subjectId: nieuw.subjectId,
      email: "nieuw@example.nl",
      inviteLink: "/wachtwoord?token=abc%2B1",
      expiresAt: "2030-01-08T12:00:00Z",
    }, 201))
    fake.on("GET", lijst, json({ items: [nieuw], total: 1 }))
    const schrijf = vi.fn().mockResolvedValue(undefined)
    vi.stubGlobal("navigator", { clipboard: { writeText: schrijf } })

    await knop(wrapper, "Nieuwe Gebruiker").trigger("click")
    await wrapper.get("#nieuw-email").setValue("nieuw@example.nl")
    await wrapper.get("#nieuw-voornaam").setValue("Nina")
    await wrapper.get("#nieuw-achternaam").setValue("Nieuw")
    await wrapper.get('[data-testid="nieuw-rol-Adviseur"]').setValue(true)
    await wrapper.get('[data-testid="nieuw-rol-Klant"]').setValue(true)
    await wrapper.get("form:not([role=search])").trigger("submit")
    await flushPromises()

    const post = fake.calls.find((c) => c.method === "POST" && c.url === "/auth/gebruikers")!
    expect(JSON.parse(post.body!)).toEqual({
      email: "nieuw@example.nl", voornaam: "Nina", achternaam: "Nieuw", roles: ["Klant", "Adviseur"],
    })
    const link = (wrapper.get("#uitnodigingslink").element as HTMLInputElement).value
    expect(link).toBe(`${location.origin}/wachtwoord?token=abc%2B1`)
    expect(wrapper.get('[data-testid="eenmalig"]').text()).toContain("maar één keer")
    expect(wrapper.find("form:not([role=search])").exists()).toBe(false)

    await knop(wrapper, "Kopieer link").trigger("click")
    await flushPromises()
    expect(schrijf).toHaveBeenCalledWith(link)

    await knop(wrapper, "Sluiten").trigger("click")
    expect(wrapper.find("#uitnodigingslink").exists()).toBe(false)
  })

  it("vraagt om minimaal één rol bij aanmaken en toont gebruiker_bestaat in het Nederlands", async () => {
    const { fake, wrapper } = await opzet([])
    fake.on("POST", "/auth/gebruikers", json({ code: "gebruiker_bestaat", message: "SERVERTEKST" }, 409))
    await knop(wrapper, "Nieuwe Gebruiker").trigger("click")
    await wrapper.get("#nieuw-email").setValue("a@example.nl")
    await wrapper.get("#nieuw-voornaam").setValue("A")
    await wrapper.get("#nieuw-achternaam").setValue("B")
    await wrapper.get("form:not([role=search])").trigger("submit")
    await flushPromises()
    expect(wrapper.get("form:not([role=search]) [role=alert]").text()).toBe("Kies minimaal één rol.")
    expect(fake.calls.some((c) => c.method === "POST" && c.url === "/auth/gebruikers")).toBe(false)

    await wrapper.get('[data-testid="nieuw-rol-Klant"]').setValue(true)
    await wrapper.get("form:not([role=search])").trigger("submit")
    await flushPromises()
    expect(wrapper.get("form:not([role=search]) [role=alert]").text()).toContain("bestaat al een Gebruiker")
    expect(wrapper.text()).not.toContain("SERVERTEKST")
  })

  it("geeft een nieuwe uitnodigingslink uit voor een bestaande Gebruiker", async () => {
    const g = aGebruiker({ email: "a@example.nl", status: "Uitgenodigd" })
    const { fake, wrapper } = await opzet([g])
    fake.on("POST", `/auth/gebruikers/${g.subjectId}/uitnodiging`, json({
      subjectId: g.subjectId, email: "a@example.nl", inviteLink: "https://x.example/wachtwoord?token=nieuw", expiresAt: "2030-01-08T12:00:00Z",
    }))
    await knop(rij(wrapper, "a@example.nl"), "Nieuwe uitnodiging").trigger("click")
    await flushPromises()
    expect((wrapper.get("#uitnodigingslink").element as HTMLInputElement).value).toBe("https://x.example/wachtwoord?token=nieuw")
    expect(wrapper.text()).toContain("Uitnodigingslink voor a@example.nl")
  })

  it("toont een melding als de lijst niet geladen kan worden", async () => {
    const fake = createFakeFetch()
    fake.on("GET", lijst, apiFout("geen_toegang", 403))
    fake.on("GET", "/auth/me", json(aSessie()))
    const api = createApiClient({ fetch: fake.fetch })
    const session = createSession({ api, naarLogin: () => {} })
    const wrapper = mount(GebruikersView, {
      global: { plugins: [createTestI18n()], provide: { [apiKey as symbol]: api, [sessionKey as symbol]: session } },
    })
    await flushPromises()
    expect(wrapper.get("[role=alert]").text()).toBe("U heeft hier geen toegang toe.")
  })
})
