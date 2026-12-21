import { describe, expect, it } from "vitest"
import { createMemoryHistory, createRouter } from "vue-router"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { aSessie } from "@/test/support/builders"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { installAuthGuard } from "./guard"
import { createSession } from "./useSession"

function opzet(ingelogd: boolean) {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("xsrf"))
  fake.on("GET", "/auth/me", ingelogd ? json(aSessie()) : apiFout("niet_ingelogd", 401))
  fake.on("POST", "/auth/refresh", apiFout("niet_ingelogd", 401))
  const session = createSession({ api: createApiClient({ fetch: fake.fetch }), naarLogin: () => {} })
  const router = createRouter({ history: createMemoryHistory(), routes })
  installAuthGuard(router, session)
  return { router, fake }
}

describe("auth guard", () => {
  it("stuurt een anonieme gebruiker naar /login?terug=<pad>", async () => {
    const { router } = opzet(false)
    await router.push("/dossiers/42?zoek=jansen")
    expect(router.currentRoute.value.path).toBe("/login")
    expect(router.currentRoute.value.query.terug).toBe("/dossiers/42?zoek=jansen")
  })

  it("laat een ingelogde gebruiker door", async () => {
    const { router } = opzet(true)
    await router.push("/dossiers/42")
    expect(router.currentRoute.value.path).toBe("/dossiers/42")
  })

  it("stuurt een ingelogde gebruiker weg van /login naar terug", async () => {
    const { router } = opzet(true)
    await router.push("/login?terug=/dossiers/42")
    expect(router.currentRoute.value.path).toBe("/dossiers/42")
  })

  it("negeert een externe terug-url", async () => {
    const { router } = opzet(true)
    await router.push("/login?terug=//evil.example")
    expect(router.currentRoute.value.path).toBe("/dossiers")
  })

  it("laat /wachtwoord zonder sessie-check toe", async () => {
    const { router, fake } = opzet(false)
    await router.push("/wachtwoord?token=abc")
    expect(router.currentRoute.value.path).toBe("/wachtwoord")
    expect(fake.count("GET", "/auth/me")).toBe(0)
  })
})
