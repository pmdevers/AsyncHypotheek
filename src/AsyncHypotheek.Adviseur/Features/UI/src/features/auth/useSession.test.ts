import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"
import { createApiClient } from "@/lib/api"
import { aSessie } from "@/test/support/builders"
import { apiFout, createFakeFetch, json, noContent, text } from "@/test/support/fakeFetch"
import { createSession } from "./useSession"

function opzet() {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("xsrf"))
  const api = createApiClient({ fetch: fake.fetch })
  const naarLogin = vi.fn()
  const session = createSession({ api, naarLogin })
  return { fake, session, naarLogin }
}

describe("useSession", () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date("2030-01-01T12:00:00Z"))
  })
  afterEach(() => vi.useRealTimers())

  it("laadt de sessie via GET /auth/me", async () => {
    const { fake, session } = opzet()
    fake.on("GET", "/auth/me", json(aSessie()))
    await session.laad()
    expect(session.ingelogd.value).toBe(true)
    expect(session.sessie.value?.name).toBe("Anna de Vries")
  })

  it("is niet ingelogd als /auth/me 401 geeft en de refresh mislukt", async () => {
    const { fake, session, naarLogin } = opzet()
    fake.on("GET", "/auth/me", apiFout("niet_ingelogd", 401))
    fake.on("POST", "/auth/refresh", apiFout("niet_ingelogd", 401))
    await session.laad()
    expect(session.ingelogd.value).toBe(false)
    expect(session.geladen.value).toBe(true)
    expect(naarLogin).not.toHaveBeenCalled()
  })

  it("logt in met het vaste domein Adviseur", async () => {
    const { fake, session } = opzet()
    fake.on("POST", "/auth/login", json(aSessie()))
    await session.login("adviseur@example.nl", "geheim")
    expect(JSON.parse(fake.calls.find((c) => c.url === "/auth/login")!.body!)).toEqual({
      domain: "Adviseur",
      email: "adviseur@example.nl",
      password: "geheim",
    })
    expect(session.ingelogd.value).toBe(true)
  })

  it("ververst ongeveer een minuut voor expiresAt", async () => {
    const { fake, session } = opzet()
    fake.on("GET", "/auth/me", json(aSessie({ expiresAt: "2030-01-01T12:15:00Z" })))
    fake.on("POST", "/auth/refresh", json(aSessie({ expiresAt: "2030-01-01T12:30:00Z" })))
    await session.laad()

    await vi.advanceTimersByTimeAsync(13 * 60_000 + 59_000)
    expect(fake.count("POST", "/auth/refresh")).toBe(0)
    await vi.advanceTimersByTimeAsync(1_000)
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
    expect(session.sessie.value?.expiresAt).toBe("2030-01-01T12:30:00Z")

    // The next refresh is planned from the new expiry.
    await vi.advanceTimersByTimeAsync(14 * 60_000 + 59_000)
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
    await vi.advanceTimersByTimeAsync(1_000)
    expect(fake.count("POST", "/auth/refresh")).toBe(2)
  })

  it("gaat naar login als de refresh mislukt", async () => {
    const { fake, session, naarLogin } = opzet()
    fake.on("GET", "/auth/me", json(aSessie({ expiresAt: "2030-01-01T12:02:00Z" })))
    fake.on("POST", "/auth/refresh", apiFout("sessie_verlopen", 401))
    await session.laad()
    await vi.advanceTimersByTimeAsync(60_000)
    expect(session.ingelogd.value).toBe(false)
    expect(naarLogin).toHaveBeenCalledOnce()
  })

  it("zonder timer-lus als de sessie bijna verloopt", async () => {
    const { fake, session } = opzet()
    fake.on("GET", "/auth/me", json(aSessie({ expiresAt: "2030-01-01T12:00:10Z" })))
    fake.on("POST", "/auth/refresh", json(aSessie({ expiresAt: "2030-01-01T12:00:10Z" })))
    await session.laad()
    await vi.advanceTimersByTimeAsync(5_000)
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
    await vi.advanceTimersByTimeAsync(4_000)
    expect(fake.count("POST", "/auth/refresh")).toBe(1)
  })

  it("logt uit, wist de sessie en gaat naar login", async () => {
    const { fake, session, naarLogin } = opzet()
    fake.on("GET", "/auth/me", json(aSessie()))
    fake.on("POST", "/auth/logout", noContent())
    await session.laad()
    await session.logout()
    expect(fake.count("POST", "/auth/logout")).toBe(1)
    expect(session.ingelogd.value).toBe(false)
    expect(naarLogin).toHaveBeenCalledOnce()
  })
})
