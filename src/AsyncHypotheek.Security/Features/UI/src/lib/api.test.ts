import { describe, expect, it, vi } from "vitest"
import { ApiError, createApiClient } from "@/lib/api"
import { apiFout, createFakeFetch, json, noContent, text } from "@/test/support/fakeFetch"

function setup() {
  const fake = createFakeFetch()
  const onUnauthorized = vi.fn()
  const client = createApiClient({ fetch: fake.fetch, onUnauthorized })
  fake.on("GET", "/auth/antiforgery/token", text("token-1"))
  return { fake, client, onUnauthorized }
}

describe("api client", () => {
  it("stuurt geen antiforgery-header bij GET", async () => {
    const { fake, client } = setup()
    fake.on("GET", "/api/dossiers", json([]))
    await client.get("/api/dossiers")
    expect(fake.calls[0]!.headers.has("X-XSRF-TOKEN")).toBe(false)
    expect(fake.count("GET", "/auth/antiforgery/token")).toBe(0)
  })

  it("haalt het antiforgery-token eenmalig op en stuurt het mee bij POST", async () => {
    const { fake, client } = setup()
    fake.on("POST", "/api/x", noContent())
    await client.post("/api/x", { a: 1 })
    await client.post("/api/x", { a: 2 })
    expect(fake.count("GET", "/auth/antiforgery/token")).toBe(1)
    const posts = fake.calls.filter((c) => c.method === "POST")
    expect(posts.map((p) => p.headers.get("X-XSRF-TOKEN"))).toEqual(["token-1", "token-1"])
    expect(posts[0]!.body).toBe('{"a":1}')
  })

  it("vernieuwt het antiforgery-token eenmaal na antiforgery_ongeldig", async () => {
    const { fake, client } = setup()
    fake.on("GET", "/auth/antiforgery/token", text("oud"), text("nieuw"))
    fake.on("POST", "/api/x", apiFout("antiforgery_ongeldig", 400), noContent())
    await client.post("/api/x")
    const posts = fake.calls.filter((c) => c.method === "POST")
    expect(posts.map((p) => p.headers.get("X-XSRF-TOKEN"))).toEqual(["oud", "nieuw"])
  })

  it("ververst bij 401 één keer en probeert het één keer opnieuw", async () => {
    const { fake, client, onUnauthorized } = setup()
    fake.on("GET", "/api/dossiers", apiFout("token_verlopen", 401), json([{ id: 1 }]))
    fake.on("POST", "/auth/refresh", json({}))
    await expect(client.get("/api/dossiers")).resolves.toEqual([{ id: 1 }])
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
    expect(fake.count("GET", "/api/dossiers")).toBe(2)
    expect(fake.calls.find((c) => c.url === "/auth/refresh")!.headers.get("X-XSRF-TOKEN")).toBe("token-1")
    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it("loopt niet vast als de retry opnieuw 401 geeft", async () => {
    const { fake, client, onUnauthorized } = setup()
    fake.on("GET", "/api/dossiers", apiFout("token_verlopen", 401))
    fake.on("POST", "/auth/refresh", json({}))
    await expect(client.get("/api/dossiers")).rejects.toMatchObject({ status: 401, code: "token_verlopen" })
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
    expect(fake.count("GET", "/api/dossiers")).toBe(2)
    expect(onUnauthorized).toHaveBeenCalledTimes(1)
  })

  it("stuurt door naar login als de refresh mislukt, zonder retry", async () => {
    const { fake, client, onUnauthorized } = setup()
    fake.on("GET", "/api/dossiers", apiFout("token_verlopen", 401))
    fake.on("POST", "/auth/refresh", apiFout("sessie_ongeldig", 401))
    const error = await client.get("/api/dossiers").catch((e: unknown) => e)
    expect(error).toBeInstanceOf(ApiError)
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
    expect(fake.count("GET", "/api/dossiers")).toBe(1)
    expect(onUnauthorized).toHaveBeenCalledTimes(1)
  })

  it("ververst niet bij een 401 van login", async () => {
    const { fake, client, onUnauthorized } = setup()
    fake.on("POST", "/auth/login", apiFout("onjuiste_gegevens", 401))
    await expect(client.post("/auth/login", {})).rejects.toMatchObject({ code: "onjuiste_gegevens" })
    expect(fake.count("POST", "/auth/refresh")).toBe(0)
    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it("deelt één refresh tussen gelijktijdige 401's", async () => {
    const { fake, client } = setup()
    fake.on("GET", "/api/a", apiFout("token_verlopen", 401), json("a"))
    fake.on("GET", "/api/b", apiFout("token_verlopen", 401), json("b"))
    fake.on("POST", "/auth/refresh", json({}))
    await expect(Promise.all([client.get("/api/a"), client.get("/api/b")])).resolves.toEqual(["a", "b"])
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
  })
})
