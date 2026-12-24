import { describe, expect, it } from "vitest"
import { createMemoryHistory, createRouter } from "vue-router"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { aSessie } from "@/test/support/builders"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { installAuthGuard } from "./guard"
import { createSession } from "./useSession"

function opzet(sessie: ReturnType<typeof aSessie> | null) {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("xsrf"))
  fake.on("GET", "/auth/me", sessie ? json(sessie) : apiFout("niet_ingelogd", 401))
  fake.on("POST", "/auth/refresh", apiFout("niet_ingelogd", 401))
  const session = createSession({ api: createApiClient({ fetch: fake.fetch }), naarLogin: () => {} })
  const router = createRouter({ history: createMemoryHistory(), routes })
  installAuthGuard(router, session)
  return router
}

describe("auth guard", () => {
  it("stuurt een anonieme gebruiker naar /login?terug=<pad>", async () => {
    const router = opzet(null)
    await router.push("/gebruikers?x=1")
    expect(router.currentRoute.value.path).toBe("/login")
    expect(router.currentRoute.value.query.terug).toBe("/gebruikers?x=1")
  })

  it("laat een Beheerder door", async () => {
    const router = opzet(aSessie())
    await router.push("/gebruikers")
    expect(router.currentRoute.value.name).toBe("gebruikers")
  })

  it("stuurt een ingelogde niet-Beheerder naar geen-toegang", async () => {
    const router = opzet(aSessie({ roles: ["Adviseur", "Klant"] }))
    await router.push("/gebruikers")
    expect(router.currentRoute.value.name).toBe("geen-toegang")
  })

  it("laat een niet-Beheerder op /login om opnieuw in te loggen", async () => {
    const router = opzet(aSessie({ roles: ["Adviseur"] }))
    await router.push("/login")
    expect(router.currentRoute.value.name).toBe("login")
  })

  it("stuurt een Beheerder weg van /login naar terug", async () => {
    const router = opzet(aSessie())
    await router.push("/login?terug=/gebruikers?zoek=a")
    expect(router.currentRoute.value.fullPath).toBe("/gebruikers?zoek=a")
  })

  it("negeert een externe terug-url", async () => {
    const router = opzet(aSessie())
    await router.push("/login?terug=//evil.example")
    expect(router.currentRoute.value.path).toBe("/gebruikers")
  })
})
