import { describe, expect, it, vi } from "vitest"
import { createApiClient } from "@/lib/api"
import { aSessie } from "@/test/support/builders"
import { apiFout, createFakeFetch, json, noContent, text } from "@/test/support/fakeFetch"
import { createSession } from "./useSession"

function opzet() {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("xsrf"))
  const naarLogin = vi.fn()
  const session = createSession({ api: createApiClient({ fetch: fake.fetch }), naarLogin })
  return { fake, session, naarLogin }
}

describe("useSession", () => {
  it("logt in met portal beheer", async () => {
    const { fake, session } = opzet()
    fake.on("POST", "/auth/login", json(aSessie()))
    await session.login("beheer@example.nl", "geheim")
    expect(JSON.parse(fake.calls.find((c) => c.url === "/auth/login")!.body!)).toEqual({
      email: "beheer@example.nl",
      password: "geheim",
      portal: "beheer",
    })
    expect(session.ingelogd.value).toBe(true)
    expect(session.isBeheerder.value).toBe(true)
  })

  it("is geen Beheerder zonder de rol Beheerder", async () => {
    const { fake, session } = opzet()
    fake.on("GET", "/auth/me", json(aSessie({ roles: ["Adviseur"] })))
    await session.laad()
    expect(session.ingelogd.value).toBe(true)
    expect(session.isBeheerder.value).toBe(false)
  })

  it("is niet ingelogd als /auth/me 401 geeft", async () => {
    const { fake, session, naarLogin } = opzet()
    fake.on("GET", "/auth/me", apiFout("niet_ingelogd", 401))
    fake.on("POST", "/auth/refresh", apiFout("niet_ingelogd", 401))
    await session.laad()
    expect(session.ingelogd.value).toBe(false)
    expect(session.geladen.value).toBe(true)
    expect(naarLogin).not.toHaveBeenCalled()
  })

  it("wist de sessie bij uitloggen, ook als de server faalt, en gaat naar login", async () => {
    const { fake, session, naarLogin } = opzet()
    fake.on("GET", "/auth/me", json(aSessie()))
    fake.on("POST", "/auth/logout", apiFout("sessie_ongeldig", 500))
    await session.laad()
    await session.logout()
    expect(session.ingelogd.value).toBe(false)
    expect(naarLogin).toHaveBeenCalledTimes(1)
  })

  it("wist de sessie en gaat naar login na uitloggen", async () => {
    const { fake, session, naarLogin } = opzet()
    fake.on("GET", "/auth/me", json(aSessie()))
    fake.on("POST", "/auth/logout", noContent())
    await session.laad()
    await session.logout()
    expect(session.sessie.value).toBeNull()
    expect(naarLogin).toHaveBeenCalledTimes(1)
  })
})
