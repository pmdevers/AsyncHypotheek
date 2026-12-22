import { describe, expect, it, vi } from "vitest"
import { createApiClient } from "@/lib/api"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { maakDossier, zorgVoorHypotheekgever } from "./nieuwDossier"

const regiseurId = "11111111-1111-1111-1111-111111111111"
const hypotheekgeverId = "33333333-3333-3333-3333-333333333333"
const dossierId = "44444444-4444-4444-4444-444444444444"

function opzet() {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("token"))
  return { fake, api: createApiClient({ fetch: fake.fetch }), wacht: vi.fn(async () => {}) }
}

describe("zorgVoorHypotheekgever", () => {
  it("gebruikt een bestaande Hypotheekgever zonder aanroep", async () => {
    const o = opzet()
    expect(await zorgVoorHypotheekgever(o.api, { id: hypotheekgeverId })).toBe(hypotheekgeverId)
    expect(o.fake.calls).toHaveLength(0)
  })

  it("maakt een nieuwe Hypotheekgever met antiforgery-header", async () => {
    const o = opzet()
    o.fake.on("POST", "/api/hypotheekgevers", json({ hypotheekgeverId }, 202))
    expect(await zorgVoorHypotheekgever(o.api, { voornaam: "Jan", achternaam: "Jansen" })).toBe(hypotheekgeverId)
    const post = o.fake.calls.find((c) => c.method === "POST" && c.url === "/api/hypotheekgevers")!
    expect(JSON.parse(post.body!)).toEqual({ voornaam: "Jan", achternaam: "Jansen" })
    expect(post.headers.get("X-XSRF-TOKEN")).toBe("token")
  })
})

describe("maakDossier", () => {
  it("maakt het Dossier en wacht tot het zichtbaar is (404 daarna 200)", async () => {
    const o = opzet()
    o.fake.on("POST", "/api/dossiers", json({ dossierId }, 202))
    o.fake.on("GET", `/api/dossiers/${dossierId}`, apiFout("dossier_niet_gevonden", 404), json({}))
    const resultaat = await maakDossier(o.api, regiseurId, hypotheekgeverId, { wacht: o.wacht })
    expect(resultaat).toEqual({ dossierId, zichtbaar: true })
    expect(JSON.parse(o.fake.calls.find((c) => c.method === "POST" && c.url === "/api/dossiers")!.body!)).toEqual({ regiseurId, hypotheekgeverId })
    expect(o.fake.count("GET", `/api/dossiers/${dossierId}`)).toBe(2)
  })

  it("geeft zichtbaar=false na ongeveer 5 s van 404's", async () => {
    const o = opzet()
    o.fake.on("POST", "/api/dossiers", json({ dossierId }, 202))
    o.fake.on("GET", `/api/dossiers/${dossierId}`, apiFout("dossier_niet_gevonden", 404))
    const resultaat = await maakDossier(o.api, regiseurId, hypotheekgeverId, { wacht: o.wacht })
    expect(resultaat).toEqual({ dossierId, zichtbaar: false })
    expect(o.fake.count("GET", `/api/dossiers/${dossierId}`)).toBe(10)
  })

  it("probeert opnieuw zolang de nieuwe Hypotheekgever onbekend is", async () => {
    const o = opzet()
    o.fake.on("POST", "/api/dossiers", apiFout("hypotheekgever_onbekend", 400), apiFout("hypotheekgever_onbekend", 400), json({ dossierId }, 202))
    o.fake.on("GET", `/api/dossiers/${dossierId}`, json({}))
    const resultaat = await maakDossier(o.api, regiseurId, hypotheekgeverId, { wacht: o.wacht })
    expect(resultaat.zichtbaar).toBe(true)
    expect(o.fake.count("POST", "/api/dossiers")).toBe(3)
  })

  it("geeft op na de wachttijd voor de Hypotheekgever", async () => {
    const o = opzet()
    o.fake.on("POST", "/api/dossiers", apiFout("hypotheekgever_onbekend", 400))
    await expect(maakDossier(o.api, regiseurId, hypotheekgeverId, { wacht: o.wacht })).rejects.toMatchObject({ code: "hypotheekgever_onbekend" })
  })

  it("probeert niet opnieuw bij andere fouten", async () => {
    const o = opzet()
    o.fake.on("POST", "/api/dossiers", apiFout("regiseur_onbekend", 400))
    await expect(maakDossier(o.api, regiseurId, hypotheekgeverId, { wacht: o.wacht })).rejects.toMatchObject({ code: "regiseur_onbekend" })
    expect(o.fake.count("POST", "/api/dossiers")).toBe(1)
  })
})
